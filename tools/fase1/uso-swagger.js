#!/usr/bin/env node
'use strict';

/**
 * Simula o uso da API pelo Swagger UI (seção 7 do plano) e interrompe no primeiro status divergente.
 *
 *   node fase1/uso-swagger.js               sem janela, para conferir
 *   node fase1/uso-swagger.js --visivel     com janela, no ritmo de uma pessoa
 *   node fase1/uso-swagger.js --evidencia   também grava docs/fase-1/evidencias/uso-swagger.md
 */

const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright');
const { iniciarAmbiente, RAIZ, SAIDA } = require('./ambiente');
const { SwaggerUi } = require('./swagger-ui');
const { CENARIOS, novoContexto } = require('./cenarios-de-uso');

const visivel = process.argv.includes('--visivel');
const gravarEvidencia = process.argv.includes('--evidencia');

function relatorio(resultados, contexto, segundos) {
  const linhas = [
    '# Simulação de uso pelo Swagger',
    '',
    `Gerado por \`tools/fase1/uso-swagger.js\` em ${new Date().toLocaleString('pt-BR')}.`,
    'A API roda em Release, com SQL Server num banco descartável. Cada passo usa o **Try it out** do Swagger UI.',
    '',
    `**${resultados.filter((r) => r.ok).length} de ${CENARIOS.length} passos conforme o esperado**, em ${segundos} s.`,
    '',
    '| # | Ação | Esperado | Observado | Resultado |',
    '|---|---|---|---|---|',
    ...resultados.map((r, i) =>
      `| ${i + 1} | ${r.titulo} | ${r.esperado} | ${r.observado.replace(/\|/g, '/').replace(/\s+/g, ' ')} | ${r.ok ? 'OK' : '**FALHOU**'} |`),
  ];

  if (contexto.linhaDoLog) {
    const { '@t': quando, RequestMethod, StatusCode, CorrelationId, TraceId, UserId } = contexto.linhaDoLog;
    linhas.push('', '## Registro do passo 15 no log', '', '```json',
      JSON.stringify({ '@t': quando, RequestMethod, StatusCode, CorrelationId, TraceId, UserId }, null, 2), '```');
  }

  return `${linhas.join('\n')}\n`;
}

async function main() {
  const inicio = Date.now();
  const capturas = path.join(SAIDA, 'uso');
  fs.mkdirSync(capturas, { recursive: true });

  const ambiente = await iniciarAmbiente({ nome: 'uso' });
  const navegador = await chromium.launch({ headless: !visivel });
  const resultados = [];
  let contexto = {};

  try {
    const page = await navegador.newPage({ viewport: { width: 1366, height: 768 } });
    page.setDefaultTimeout(20000);
    const ui = new SwaggerUi(page, ambiente.baseUrl, { pausaMs: visivel ? 900 : 0 });
    await ui.abrir();
    contexto = novoContexto(ui, ambiente);

    for (const [indice, cenario] of CENARIOS.entries()) {
      const numero = String(indice + 1).padStart(2, '0');
      try {
        const observado = await cenario.executar(contexto);
        resultados.push({ ...cenario, observado, ok: true });
        console.log(`OK     ${numero} ${cenario.titulo}: ${observado}`);
        await page.screenshot({ path: path.join(capturas, `${numero}.png`) });
      } catch (erro) {
        resultados.push({ ...cenario, observado: erro.message, ok: false });
        console.log(`FALHOU ${numero} ${cenario.titulo}: ${erro.message}`);
        await page.screenshot({ path: path.join(capturas, `${numero}-falha.png`) });
        break;
      }
    }
  } finally {
    await navegador.close();
    await ambiente.parar();
  }

  const aprovados = resultados.filter((r) => r.ok).length;
  const texto = relatorio(resultados, contexto, Math.round((Date.now() - inicio) / 1000));
  fs.writeFileSync(path.join(SAIDA, 'uso-swagger.md'), texto);
  if (gravarEvidencia && aprovados === CENARIOS.length) {
    const destino = path.join(RAIZ, 'docs', 'fase-1', 'evidencias');
    fs.mkdirSync(destino, { recursive: true });
    fs.writeFileSync(path.join(destino, 'uso-swagger.md'), texto);
  }

  console.log(`\n${aprovados} de ${CENARIOS.length} passos conforme o esperado.`);
  process.exitCode = aprovados === CENARIOS.length ? 0 : 1;
}

main().catch((erro) => {
  console.error(erro.message);
  process.exitCode = 1;
});
