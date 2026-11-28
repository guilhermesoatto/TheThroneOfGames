'use strict';

/**
 * Sobe o Prometheus e o Grafana de docker-compose.carga.yml e fotografa o painel.
 *
 * Para abrir o painel no navegador, defina GF_SECURITY_ADMIN_PASSWORD antes de executar e entre
 * como "admin". Sem a variável, a senha é gerada na hora e não é exibida.
 */

const { execFileSync } = require('node:child_process');
const path = require('node:path');
const { chromium } = require('playwright');
const { esperar, senhaForte, RAIZ } = require('../ambiente');

const ARQUIVO = path.join(RAIZ, 'docker-compose.carga.yml');
const GRAFANA = 'http://127.0.0.1:3000';
const PROMETHEUS = 'http://127.0.0.1:9090';
// Só vale enquanto os contêineres existirem.
const senhaDoAdmin = process.env.GF_SECURITY_ADMIN_PASSWORD || senhaForte();

function compose(...argumentos) {
  execFileSync('docker', ['compose', '-f', ARQUIVO, ...argumentos], {
    stdio: 'inherit',
    env: { ...process.env, GF_SECURITY_ADMIN_PASSWORD: senhaDoAdmin },
  });
}

async function aguardar(descricao, condicao, segundos = 90) {
  for (let i = 0; i < segundos; i++) {
    try {
      if (await condicao()) return;
    } catch {
      // Ainda subindo.
    }
    await esperar(1000);
  }
  throw new Error(`${descricao} não ficou pronto em ${segundos} s`);
}

async function subir() {
  // "never": o comando não baixa imagens. Elas precisam estar no computador (docker pull).
  compose('up', '-d', '--pull', 'never');
  await aguardar('O Grafana', async () => (await fetch(`${GRAFANA}/api/health`)).ok);
  await aguardar('O Prometheus', async () => (await fetch(`${PROMETHEUS}/-/healthy`)).ok);
}

async function aguardarColetaDaApi() {
  await aguardar('A coleta da API pelo Prometheus', async () => {
    const consulta = encodeURIComponent('up{job="api-monolithic"}');
    const resposta = await (await fetch(`${PROMETHEUS}/api/v1/query?query=${consulta}`)).json();
    return resposta.data.result.some((serie) => serie.value[1] === '1');
  }, 60);
}

/** Salva uma imagem do painel com o intervalo que vai de `inicio` até `fim`. */
async function fotografar(inicio, destino, fim = new Date()) {
  const navegador = await chromium.launch();
  try {
    const contexto = await navegador.newContext({ viewport: { width: 1600, height: 1200 } });
    // O cookie da sessão fica no contexto, e a senha só é enviada ao Grafana local.
    const entrada = await contexto.request.post(`${GRAFANA}/login`,
      { data: { user: 'admin', password: senhaDoAdmin }, timeout: 15000 });
    if (!entrada.ok()) throw new Error(`o Grafana recusou o login (${entrada.status()})`);

    const page = await contexto.newPage();
    await page.goto(`${GRAFANA}/d/fcg-carga?orgId=1&kiosk&theme=light` +
      `&from=${inicio.getTime() - 10000}&to=${fim.getTime()}`, { timeout: 30000 });
    await page.getByText('Memória da API').first().waitFor({ timeout: 20000 });
    // Os gráficos chegam depois do título; o painel se atualiza sozinho, então a espera é fixa.
    await page.waitForTimeout(4000);
    await page.screenshot({ path: destino });
  } finally {
    await navegador.close();
  }
}

const derrubar = () => compose('down');

module.exports = { subir, aguardarColetaDaApi, fotografar, derrubar, GRAFANA };
