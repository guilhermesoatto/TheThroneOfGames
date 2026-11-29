'use strict';

/**
 * Reúne o que o vídeo mostra, a partir do próprio repositório: resultado dos testes e cobertura,
 * histórico de TDD, trechos do código e resultados de carga.
 */

const { execFileSync, spawnSync } = require('node:child_process');
const fs = require('node:fs');
const path = require('node:path');
const { RAIZ } = require('../ambiente');

const PROJETOS = ['Domain', 'Application', 'Infrastructure', 'Architecture', 'E2E', 'Integration'];
const CAMADAS = ['Domain', 'Application', 'Infrastructure', 'API'];

const git = (...args) => execFileSync('git', args, { cwd: RAIZ, encoding: 'utf8' }).trim();
const ler = (arquivo) => fs.readFileSync(path.join(RAIZ, arquivo), 'utf8').replace(/^﻿/, '').replace(/\r\n/g, '\n');

/** Trecho de um arquivo a partir de uma marca, até fechar o bloco aberto por ela. */
function trecho(arquivo, marca, { maximo = 40 } = {}) {
  const linhas = ler(arquivo).split('\n');
  const inicio = linhas.findIndex((l) => l.includes(marca));
  if (inicio < 0) throw new Error(`marca não encontrada em ${arquivo}: ${marca}`);

  let aberto = 0;
  let abriu = false;
  let fim = inicio;
  for (; fim < linhas.length && fim - inicio < maximo; fim++) {
    for (const letra of linhas[fim]) {
      if (letra === '{') { aberto++; abriu = true; }
      if (letra === '}') aberto--;
    }
    if ((abriu && aberto <= 0) || (!abriu && linhas[fim].trimEnd().endsWith(';'))) break;
  }

  const bloco = linhas.slice(inicio, fim + 1);
  const recuo = Math.min(...bloco.filter((l) => l.trim()).map((l) => l.length - l.trimStart().length));
  return bloco.map((l) => l.slice(recuo)).join('\n');
}

function rodarTestes(pasta, comMongo) {
  const resultados = path.join(pasta, 'testes');
  fs.rmSync(resultados, { recursive: true, force: true });
  const servidor = process.env.INTEGRATION_DB_CONNECTION ||
    `Server=${process.env.FCG_SQL_SERVER || 'localhost\\SQLEXPRESS'};Integrated Security=True;TrustServerCertificate=true;Encrypt=false`;

  const linhas = PROJETOS.map((projeto) => {
    const args = ['test', `TheThroneOfGames.${projeto}.Tests`, '--nologo', '--collect:XPlat Code Coverage',
      '--results-directory', path.join(resultados, projeto)];
    if (projeto === 'Integration' && !comMongo) args.push('--filter', 'FullyQualifiedName!~RegistroDeEventosMongo');
    console.log(`   testes: ${projeto}`);
    const execucao = spawnSync('dotnet', args,
      { cwd: RAIZ, encoding: 'utf8', env: { ...process.env, INTEGRATION_DB_CONNECTION: servidor } });
    const resumo = (execucao.stdout.match(/(Aprovado!|Com falha!|Passed!|Failed!)[^\n]+/) || [])[0];
    if (execucao.status !== 0 || !resumo) {
      throw new Error(`os testes de ${projeto} falharam:\n${execucao.stdout.slice(-3000)}`);
    }
    return {
      projeto,
      resumo: resumo.replace(/, Dura[^-]+-/, ' -').replace(/\s+/g, ' ').trim(),
      aprovados: Number(/(?:Aprovado|Passed):\s+(\d+)/.exec(resumo)[1]),
    };
  });

  return { linhas, total: linhas.reduce((s, l) => s + l.aprovados, 0), comMongo, cobertura: cobertura(resultados) };
}

function arquivos(pasta, nome) {
  return fs.readdirSync(pasta, { withFileTypes: true }).flatMap((item) => {
    const caminho = path.join(pasta, item.name);
    if (item.isDirectory()) return arquivos(caminho, nome);
    return item.name === nome ? [caminho] : [];
  });
}

/** Linhas cobertas pela união de todas as suítes, por camada, sem as migrations geradas. */
function cobertura(pasta) {
  const porArquivo = new Map();
  for (const relatorio of arquivos(pasta, 'coverage.cobertura.xml')) {
    const xml = fs.readFileSync(relatorio, 'utf8');
    const origens = [...xml.matchAll(/<source>([^<]*)<\/source>/g)].map((m) => m[1]);
    for (const classe of xml.matchAll(/<class [^>]*filename="([^"]+)"[^>]*>([\s\S]*?)<\/class>/g)) {
      const candidatos = path.isAbsolute(classe[1]) ? [classe[1]] : origens.map((o) => path.join(o, classe[1]));
      const completo = (candidatos.find((c) => fs.existsSync(c)) || candidatos[0] || classe[1]).replace(/\\/g, '/');
      if (/\/(obj|Migrations)\//.test(completo) || /\.g\.cs$/.test(completo)) continue;
      const linhas = porArquivo.get(completo) || new Map();
      for (const l of classe[2].matchAll(/<line number="(\d+)" hits="(\d+)"/g)) {
        linhas.set(l[1], (linhas.get(l[1]) || 0) + Number(l[2]));
      }
      porArquivo.set(completo, linhas);
    }
  }

  return CAMADAS.map((camada) => {
    let total = 0;
    let cobertas = 0;
    for (const [arquivo, linhas] of porArquivo) {
      if (!arquivo.includes(`/TheThroneOfGames.${camada}/`)) continue;
      total += linhas.size;
      cobertas += [...linhas.values()].filter((h) => h > 0).length;
    }
    return { camada, total, cobertas, percentual: total ? Math.round((cobertas / total) * 1000) / 10 : 0 };
  });
}

/** Tabelas em Markdown de uma seção de um arquivo de evidência. */
function tabelaDaEvidencia(arquivo, titulo) {
  const texto = ler(arquivo);
  const inicio = texto.indexOf(titulo);
  if (inicio < 0) throw new Error(`seção não encontrada em ${arquivo}: ${titulo}`);
  const linhas = texto.slice(inicio).split('\n');
  const primeira = linhas.findIndex((l) => l.startsWith('|'));
  const tabela = [];
  for (let i = primeira; i < linhas.length && linhas[i].startsWith('|'); i++) tabela.push(linhas[i]);
  const celulas = (l) => l.split('|').slice(1, -1).map((c) => c.trim().replace(/\*\*/g, ''));
  return { cabecalho: celulas(tabela[0]), linhas: tabela.slice(2).map(celulas) };
}

function historicoTdd() {
  return git('log', '--reverse', '--grep=(vermelho)', '--grep=(verde)', '--fixed-strings', '--format=%h %s')
    .split('\n');
}

function coletar(pasta, { comMongo, reaproveitar = false }) {
  const destino = path.join(pasta, 'materiais.json');
  const anterior = reaproveitar && fs.existsSync(destino) ? JSON.parse(fs.readFileSync(destino, 'utf8')) : null;
  const testes = anterior && anterior.testes.comMongo === comMongo ? anterior.testes : rodarTestes(pasta, comMongo);

  const materiais = {
    testes,
    commit: git('rev-parse', '--short', 'HEAD'),
    tdd: historicoTdd(),
    migrations: fs.readdirSync(path.join(RAIZ, 'TheThroneOfGames.Infrastructure', 'Migrations'))
      .filter((f) => /^\d+_.+\.cs$/.test(f) && !f.endsWith('.Designer.cs')).map((f) => f.replace(/\.cs$/, '')),
    carga: tabelaDaEvidencia('docs/fase-1/evidencias/carga.md', '## Resumo por perfil'),
    consulta: tabelaDaEvidencia('docs/fase-1/evidencias/carga.md', '## Consulta da biblioteca'),
  };
  fs.writeFileSync(destino, JSON.stringify(materiais, null, 2));
  return materiais;
}

module.exports = { coletar, trecho, ler };
