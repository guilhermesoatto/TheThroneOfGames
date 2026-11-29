'use strict';

/** Monta o relatório em Markdown a partir dos resumos JSON que o k6 gravou. */

const fs = require('node:fs');
const path = require('node:path');

const ORDEM = ['smoke', 'carga', 'estresse', 'pico', 'demonstracao', 'concorrencia'];
const METAS = [
  ['leitura', 'http_req_duration{tipo:leitura}', 300],
  ['aquisição', 'http_req_duration{tipo:aquisicao}', 500],
  ['login', 'http_req_duration{tipo:login}', 800],
  ['cadastro e ativação', 'http_req_duration{tipo:cadastro}', null],
];

const valores = (resumo, metrica) => {
  const m = resumo.metrics[metrica];
  return m ? m.values || m : undefined;
};

const ms = (v) => (v === undefined ? '-' : `${v < 100 ? v.toFixed(1) : Math.round(v)} ms`);
const porcento = (v) => (v === undefined ? '-' : `${(v * 100).toFixed(2)}%`);

function taxa(resumo, metrica) {
  const v = valores(resumo, metrica);
  return v ? v.rate ?? v.value : undefined;
}

function linhaDoPerfil(resumo) {
  const { fcg } = resumo;
  const pedidos = valores(resumo, 'http_reqs{scenario:uso}') || valores(resumo, 'http_reqs');
  // Sem nenhuma amostra, o k6 informa zero em tudo: a tabela mostra "-" em vez de "0.0 ms".
  const p95 = (tipo) => {
    const v = valores(resumo, `http_req_duration{tipo:${tipo}}`);
    return ms(v?.max ? v['p(95)'] : undefined);
  };
  const maximo = valores(resumo, 'vus_max');
  const nome = fcg.rotulo ? `${fcg.perfil} (${fcg.rotulo})` : fcg.perfil;

  return `| ${nome} | ${maximo ? maximo.max ?? maximo.value : '-'} | ${pedidos ? pedidos.count : '-'} | ` +
    `${porcento(taxa(resumo, 'http_req_failed{scenario:uso}'))} | ${porcento(taxa(resumo, 'checks{scenario:uso}') ?? taxa(resumo, 'checks'))} | ` +
    `${p95('leitura')} | ${p95('aquisicao')} | ${p95('login')} | ${fcg.duplicatas} | ${fcg.respostas5xx} | ` +
    `${fcg.codigoDoK6 === 0 ? 'sim' : '**não**'} |`;
}

function detalhe(resumo) {
  const { fcg } = resumo;
  const linhas = ['', `### ${fcg.perfil}${fcg.rotulo ? ` (${fcg.rotulo})` : ''}`, '',
    '| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |', '|---|---|---|---|---|---|'];
  for (const [nome, metrica, meta] of METAS) {
    const v = valores(resumo, metrica);
    if (!v || !v.max) continue;
    linhas.push(`| ${nome} | ${ms(v.med)} | ${ms(v['p(95)'])} | ${ms(v['p(99)'])} | ${ms(v.max)} | ` +
      `${meta ? `< ${meta} ms` : 'sem meta'} |`);
  }
  for (const rota of ['GET /api/game', 'GET /api/library', 'GET /api/library/available']) {
    const v = valores(resumo, `http_req_duration{name:${rota}}`);
    if (!v || !v.max) continue;
    linhas.push(`| \`${rota}\` | ${ms(v.med)} | ${ms(v['p(95)'])} | ${ms(v['p(99)'])} | ${ms(v.max)} | |`);
  }
  return linhas;
}

function linhaDaComparacao(resumo) {
  const pedidos = valores(resumo, 'http_reqs{scenario:uso}');
  const tempos = valores(resumo, 'http_req_duration{name:GET /api/library}');
  return `| ${resumo.fcg.rotulo || '-'} | ${resumo.fcg.commit} | ${pedidos ? Math.round(pedidos.count / 60) : '-'} | ` +
    `${ms(tempos?.med)} | ${ms(tempos?.['p(95)'])} | ${ms(tempos?.['p(99)'])} | ` +
    `${porcento(taxa(resumo, 'http_req_failed{scenario:uso}'))} |`;
}

function gerarRelatorio(pasta) {
  const resumos = fs.readdirSync(pasta).filter((f) => f.endsWith('.json'))
    .map((f) => JSON.parse(fs.readFileSync(path.join(pasta, f), 'utf8')))
    .filter((r) => r.fcg)
    .sort((a, b) => ORDEM.indexOf(a.fcg.perfil) - ORDEM.indexOf(b.fcg.perfil) ||
      a.fcg.rotulo.localeCompare(b.fcg.rotulo));
  if (!resumos.length) return '# Teste de carga\n\nNenhum resultado.\n';

  const { maquina } = resumos[0].fcg;
  const commits = [...new Set(resumos.map((r) => r.fcg.commit))].join(', ');
  const uso = resumos.filter((r) => !['concorrencia', 'biblioteca'].includes(r.fcg.perfil));
  const comparacoes = resumos.filter((r) => r.fcg.perfil === 'biblioteca');
  const disputa = resumos.filter((r) => r.fcg.perfil === 'concorrencia');

  const linhas = [
    '# Teste de carga',
    '',
    'Gerado por `tools/fase1/carga.js`. Cada perfil sobe a API em Release num banco SQL Server novo, com',
    '100 jogos, 3 promoções e usuários com 5 jogos cada (5 usuários no smoke e 300 nos demais).',
    'A mistura é de 60% catálogo, 20% biblioteca, 10% aquisição, 7% login e 3% cadastro e ativação, com',
    'pausas de 0,5 a 1,5 s.',
    '',
    `**Ambiente:** gerador, API e banco na mesma máquina (${maquina.processadores} CPUs lógicas, ` +
    `${maquina.memoriaGB} GB). Os números servem para comparar versões, não para estimar a capacidade em`,
    `produção. Commit medido: ${commits}.`,
  ];

  if (uso.length) {
    linhas.push('', '## Resumo por perfil', '',
      '| Perfil | VUs (máx.) | Pedidos | Falhas | Checks | p95 leitura | p95 aquisição | p95 login | Duplicatas | 5xx | Dentro das metas |',
      '|---|---|---|---|---|---|---|---|---|---|---|',
      ...uso.map(linhaDoPerfil),
      '', 'Um 409 em uma aquisição repetida é a resposta correta e não conta como falha.',
      '', '## Tempos por operação', ...uso.flatMap(detalhe));
  }

  for (const resumo of disputa) {
    const { fcg } = resumo;
    linhas.push('', `## Disputa pela mesma aquisição${fcg.rotulo ? ` (${fcg.rotulo})` : ''}`, '',
      '10 rodadas com 20 pedidos simultâneos do mesmo usuário para o mesmo jogo.', '',
      `- Checks: ${porcento(taxa(resumo, 'checks{scenario:uso}') ?? taxa(resumo, 'checks'))} ` +
      '(em cada rodada, exatamente uma aquisição e 19 respostas 409)',
      `- Itens de biblioteca gravados: ${fcg.itensDeBiblioteca}`,
      `- Duplicatas no banco: ${fcg.duplicatas}`,
      `- Respostas 5xx: ${fcg.respostas5xx}`);
  }

  if (comparacoes.length) {
    linhas.push('', '## Consulta da biblioteca', '',
      'Somente `GET /api/library`, com 20 usuários virtuais sem pausa por 60 s e bibliotecas de 50 jogos.', '',
      '| Versão | Commit | Pedidos por segundo | Mediana | p95 | p99 | Falhas |', '|---|---|---|---|---|---|---|',
      ...comparacoes.map(linhaDaComparacao));
  }

  return `${linhas.join('\n')}\n`;
}

module.exports = { gerarRelatorio };
