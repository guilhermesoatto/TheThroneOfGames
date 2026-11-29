#!/usr/bin/env node
'use strict';

/**
 * Teste de carga com k6 (seção 8 do plano). Cada perfil sobe a API em Release num banco novo,
 * roda o roteiro e confere o banco e o log.
 *
 *   node fase1/carga.js smoke carga          perfis a executar (padrão: smoke)
 *   node fase1/carga.js todos --evidencia    todos, gravando docs/fase-1/evidencias/carga.md
 *   --rotulo=<nome>                          separa os arquivos de uma execução de comparação
 *   --config=Secao:Chave=valor               repassa uma configuração à API (pode repetir)
 *   --grafana                                sobe Prometheus e Grafana e fotografa o painel
 *   --manter-grafana                         o mesmo, deixando o painel no ar ao terminar
 *   --sem-foto                               não salva a imagem do painel ao fim de cada perfil
 *
 * O k6 é procurado na variável K6_PATH e, sem ela, no PATH.
 */

const { spawn, execFileSync } = require('node:child_process');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const { iniciarAmbiente, senhaForte, RAIZ, SAIDA } = require('./ambiente');
const { gerarRelatorio } = require('./carga/relatorio');

const TODOS = ['smoke', 'carga', 'estresse', 'pico', 'demonstracao', 'concorrencia'];
// Fica fora de "todos": serve para comparar implementações, com --rotulo e --config.
const COMPARACOES = ['biblioteca'];
const PASTA = path.join(SAIDA, 'carga');

const argumentos = process.argv.slice(2);
const opcao = (nome) => argumentos.filter((a) => a.startsWith(`--${nome}=`)).map((a) => a.slice(nome.length + 3));
const pedidos = argumentos.filter((a) => !a.startsWith('--'));
const perfis = pedidos.includes('todos') ? TODOS : pedidos.length ? pedidos : ['smoke'];
const rotulo = opcao('rotulo')[0] || '';
const evidencia = argumentos.includes('--evidencia');
const manterGrafana = argumentos.includes('--manter-grafana');
// Carregado só quando pedido: depende do Docker.
const grafana = manterGrafana || argumentos.includes('--grafana') ? require('./carga/grafana') : null;
const configuracao = Object.fromEntries(opcao('config').map((par) => {
  const corte = par.indexOf('=');
  if (corte < 1) throw new Error(`--config espera Secao:Chave=valor, veio ${par}`);
  return [par.slice(0, corte).replace(/:/g, '__'), par.slice(corte + 1)];
}));

function rodarK6(ambientes, arquivos) {
  const k6 = process.env.K6_PATH || 'k6';
  const parametros = ['run', '--no-usage-report', '--quiet', path.join(__dirname, 'carga', 'roteiro-k6.js')];

  return new Promise((resolve, reject) => {
    const processo = spawn(k6, parametros, {
      stdio: ['ignore', 'pipe', 'pipe'],
      env: {
        ...process.env,
        ...ambientes,
        K6_WEB_DASHBOARD: 'true',
        K6_WEB_DASHBOARD_PORT: '-1',
        K6_WEB_DASHBOARD_EXPORT: arquivos.painel,
        RESUMO_JSON: arquivos.resumo,
      },
    });
    const saida = fs.createWriteStream(arquivos.log);
    processo.stdout.pipe(saida);
    processo.stderr.pipe(saida);
    processo.on('error', reject);
    processo.on('exit', resolve);
  });
}

function conferirBanco(ambiente) {
  const numero = (consulta) =>
    Number(ambiente.consultar(`SET NOCOUNT ON; USE [${ambiente.banco}]; ${consulta}`).trim().split(/\s+/).pop());

  return {
    itensDeBiblioteca: numero('SELECT COUNT(*) FROM ItensDaBiblioteca'),
    duplicatas: numero('SELECT COUNT(*) FROM (SELECT UsuarioId, JogoId FROM ItensDaBiblioteca ' +
      'GROUP BY UsuarioId, JogoId HAVING COUNT(*) > 1) AS repetidos'),
  };
}

function contadorDoLog() {
  const totais = { errosNoLog: 0, respostas5xx: 0 };
  const observar = (linha) => {
    if (!linha.startsWith('{"@t"')) return;
    if (linha.includes('"@l":"Error"') || linha.includes('"@l":"Fatal"')) totais.errosNoLog++;
    const status = /"StatusCode":(\d{3})/.exec(linha);
    if (status && Number(status[1]) >= 500) totais.respostas5xx++;
  };
  return { totais, observar };
}

async function executar(perfil) {
  const nome = rotulo ? `${perfil}-${rotulo}` : perfil;
  const arquivos = {
    resumo: path.join(PASTA, `${nome}.json`),
    painel: path.join(PASTA, `${nome}.html`),
    log: path.join(PASTA, `${nome}.k6.log`),
  };
  let sucesso = false;
  console.log(`== ${nome}: subindo a API num banco novo`);
  const log = contadorDoLog();
  const ambiente = await iniciarAmbiente({ nome: `carga_${perfil}`, configuracao, observarLinha: log.observar });

  try {
    if (grafana) await grafana.aguardarColetaDaApi();
    console.log(`== ${nome}: k6 em execução`);
    const inicio = new Date();
    const codigo = await rodarK6({
      BASE_URL: ambiente.baseUrl,
      PERFIL: perfil,
      ADMIN_EMAIL: ambiente.admin.email,
      ADMIN_PASSWORD: ambiente.admin.password,
      SENHA_DE_CARGA: senhaForte(),
    }, arquivos);
    if (!fs.existsSync(arquivos.resumo)) {
      throw new Error(`o k6 terminou com código ${codigo} sem resumo. Veja ${arquivos.log}`);
    }

    const resumo = JSON.parse(fs.readFileSync(arquivos.resumo, 'utf8'));
    resumo.fcg = {
      perfil, rotulo, configuracao, codigoDoK6: codigo, inicio: inicio.toISOString(),
      duracaoSegundos: Math.round((Date.now() - inicio) / 1000),
      maquina: { processadores: os.cpus().length, memoriaGB: Math.round(os.totalmem() / 1073741824) },
      commit: execFileSync('git', ['rev-parse', '--short', 'HEAD'], { cwd: RAIZ, encoding: 'utf8' }).trim(),
      ...conferirBanco(ambiente),
      ...log.totais,
      logDaApiMB: Math.round(fs.statSync(ambiente.arquivoDeLog).size / 1048576),
    };
    fs.writeFileSync(arquivos.resumo, JSON.stringify(resumo, null, 2));

    const { duplicatas, respostas5xx, errosNoLog, itensDeBiblioteca } = resumo.fcg;
    console.log(`== ${nome}: k6 ${codigo === 0 ? 'dentro das metas' : `código ${codigo}`}; ` +
      `${itensDeBiblioteca} itens de biblioteca, ${duplicatas} duplicatas, ${respostas5xx} respostas 5xx, ` +
      `${errosNoLog} erros no log`);
    if (grafana && !argumentos.includes('--sem-foto')) await fotografarPainel(nome, inicio);
    // Duplicata ou 5xx é defeito, com ou sem meta de tempo.
    sucesso = duplicatas === 0 && respostas5xx === 0 && errosNoLog === 0;
    return sucesso;
  } finally {
    await ambiente.parar();
    // O log da API de um teste longo ocupa centenas de MB: só fica quando há o que investigar.
    if (sucesso) fs.rmSync(ambiente.arquivoDeLog, { force: true });
  }
}

async function fotografarPainel(nome, inicio) {
  const imagem = path.join(PASTA, `painel-${nome}.png`);
  try {
    // Espera mais uma coleta, para o fim do teste aparecer no gráfico.
    await new Promise((resolve) => setTimeout(resolve, 7000));
    await grafana.fotografar(inicio, imagem);
  } catch (erro) {
    console.log(`== ${nome}: o painel não foi fotografado: ${erro.message.split('\n')[0]}`);
    process.exitCode = 1;
    return;
  }
  console.log(`== ${nome}: painel salvo em ${imagem}`);
  if (evidencia) {
    const destino = path.join(RAIZ, 'docs', 'fase-1', 'evidencias');
    fs.mkdirSync(destino, { recursive: true });
    fs.copyFileSync(imagem, path.join(destino, `painel-${nome}.png`));
  }
}

async function main() {
  const desconhecidos = perfis.filter((p) => !TODOS.includes(p) && !COMPARACOES.includes(p));
  if (desconhecidos.length) throw new Error(`perfil desconhecido: ${desconhecidos.join(', ')}`);
  fs.mkdirSync(PASTA, { recursive: true });

  let integro = true;
  if (grafana) await grafana.subir();
  try {
    for (const perfil of perfis) {
      integro = (await executar(perfil)) && integro;
    }
  } finally {
    if (grafana && !manterGrafana) {
      try {
        grafana.derrubar();
      } catch (erro) {
        // Não pode substituir o erro que interrompeu os testes.
        console.error(`Os contêineres do painel continuam no ar: ${erro.message.split('\n')[0]}`);
      }
    }
  }
  if (manterGrafana) console.log(`Painel no ar: ${grafana.GRAFANA}/d/fcg-carga`);

  const texto = gerarRelatorio(PASTA);
  fs.writeFileSync(path.join(PASTA, 'carga.md'), texto);
  if (evidencia) {
    const destino = path.join(RAIZ, 'docs', 'fase-1', 'evidencias');
    fs.mkdirSync(destino, { recursive: true });
    fs.writeFileSync(path.join(destino, 'carga.md'), texto);
  }
  console.log(`\nRelatório: ${path.join(PASTA, 'carga.md')}`);
  if (!integro) process.exitCode = 1;
}

main().catch((erro) => {
  console.error(erro.message);
  process.exitCode = 1;
});
