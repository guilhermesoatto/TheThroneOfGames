#!/usr/bin/env node
'use strict';

/**
 * Grava o vídeo da Fase 1 com narração e legendas.
 *
 *   node fase1/video/gravar.js                 vídeo completo, sem Docker
 *   node fase1/video/gravar.js --com-docker    carga ao vivo no Grafana e MongoDB real
 *   --cenas=ddd,opcionais                      só algumas cenas, para conferir
 *   --reaproveitar                             usa os testes da coleta anterior
 *   --ensaio                                   sem gravar e sem esperar as falas: salva a tela
 *                                              de cada fala em saida/video/ensaio, para revisão
 *
 * Saída: docs/videos/FCG_FASE1.mp4 e .srt (fora do Git) e docs/fase-1/video/ROTEIRO.md.
 * Com --com-docker, as imagens prom/prometheus, grafana/grafana:10.2.0 e um MongoDB em
 * localhost:27017 (contêiner fcg-mongo-teste) precisam estar disponíveis.
 */

const { spawn, execFileSync } = require('node:child_process');
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright');
const { iniciarAmbiente, senhaForte, esperar, RAIZ, SAIDA } = require('../ambiente');
const { SwaggerUi } = require('../swagger-ui');
const { coletar, ler } = require('./materiais');
const { montarRoteiro, roteiroEmMarkdown } = require('./roteiro');
const { sintetizar, montarTrilha, legendas } = require('./narracao');
const { Gravador, duracaoDoVideo } = require('./gravador');
const P = require('./paginas');

const PASTA = path.join(SAIDA, 'video');
const LIMITE_EM_SEGUNDOS = 15 * 60;
const MONGO = 'mongodb://localhost:27017';
const BANCO_DO_MONGO = 'fcg_video';
const CONTEINER_DO_MONGO = 'fcg-mongo-teste';
const GRAFANA = 'http://127.0.0.1:3000';

const argumentos = process.argv.slice(2);
const comDocker = argumentos.includes('--com-docker');
const reaproveitar = argumentos.includes('--reaproveitar');
const ensaio = argumentos.includes('--ensaio');
const PASTA_DO_ENSAIO = path.join(PASTA, 'ensaio');
const filtro = (argumentos.find((a) => a.startsWith('--cenas=')) || '').slice(8).split(',').filter(Boolean);

function mongosh(comando) {
  return execFileSync('docker', ['exec', CONTEINER_DO_MONGO, 'mongosh', '--quiet', BANCO_DO_MONGO, '--eval', comando],
    { encoding: 'utf8' });
}

function documentosDaEvidencia() {
  const blocos = [...ler('docs/fase-1/evidencias/mongodb.md').matchAll(/```json\n([\s\S]*?)```/g)].map((m) => m[1].trim());
  return {
    origem: 'Documentos de uma execução anterior (docs/fase-1/evidencias/mongodb.md)',
    adquirido: blocos[0], outroTitulo: 'UsuarioCadastradoPeloAdmin', outro: blocos[1],
  };
}

function documentosAoVivo() {
  const ler1 = (tipo) => mongosh(`const d = db.eventos_de_dominio.findOne({eventType: "${tipo}"});` +
    'print(d ? JSON.stringify(JSON.parse(EJSON.stringify(d, {relaxed: true})), null, 2) : "")').trim();
  const adquirido = ler1('JogoAdquirido');
  const outro = ler1('UsuarioDesativado') || ler1('UsuarioPreCadastrado');
  if (!adquirido || !outro) return documentosDaEvidencia();
  return {
    origem: `Lidos agora com o mongosh, no banco ${BANCO_DO_MONGO} desta gravação`,
    adquirido, outroTitulo: JSON.parse(outro).eventType, outro,
  };
}

async function api(baseUrl, metodo, rota, corpo, token) {
  const resposta = await fetch(baseUrl + rota, {
    method: metodo,
    headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    body: corpo ? JSON.stringify(corpo) : undefined,
  });
  const texto = await resposta.text();
  return { status: resposta.status, dados: texto ? JSON.parse(texto) : null };
}

/** Garante jogos e uma promoção para a consulta do GraphQL, se o Swagger não os criou. */
async function semearCatalogo(ambiente, token) {
  const catalogo = await api(ambiente.baseUrl, 'GET', '/api/game?genre=RPG', null, token);
  if (catalogo.dados.totalItems > 0) return;
  for (const jogo of [['Crônicas do Trono', 'RPG', 199.9], ['Reinos do Norte', 'RPG', 149.9], ['Corrida Austral', 'Corrida', 89.9]]) {
    await api(ambiente.baseUrl, 'POST', '/api/admin/game',
      { name: jogo[0], genre: jogo[1], price: jogo[2], supplier: 'Estúdio Norte' }, token);
  }
  await api(ambiente.baseUrl, 'POST', '/api/admin/promotion', {
    title: 'Semana do RPG', discountPercent: 20, categories: ['RPG'],
    startsAt: new Date(Date.now() - 86400000).toISOString(), endsAt: new Date(Date.now() + 86400000).toISOString(),
  }, token);
}

function criarContexto(page, gravador, audios) {
  let ambiente = null;
  let senhaDoPainel = null;
  const falasGravadas = [];

  const ctx = {
    page, gravador, memoria: {}, falasGravadas, cena: null,

    async ambiente() {
      ambiente ??= await iniciarAmbiente({
        nome: 'video',
        configuracao: comDocker ? { Mongo__ConnectionString: MONGO, Mongo__Database: BANCO_DO_MONGO } : {},
      });
      return ambiente;
    },

    async pararAmbiente() {
      const atual = ambiente;
      ambiente = null;
      await atual?.parar();
    },

    swagger: () => new SwaggerUi(page, ambiente.baseUrl, { pausaMs: 650 }),

    async mostrar(html) {
      await page.setContent(html, { waitUntil: 'load' });
      if (await page.evaluate(() => document.body.dataset.cortado === 'sim')) {
        throw new Error(`conteúdo cortado na tela da cena "${ctx.cena?.id}"`);
      }
      await gravador.armar();
    },

    /** Toca a fala `indice` da cena atual enquanto `acao` mexe na tela; segue quando as duas terminam. */
    async narrar(indice, acao) {
      const { texto } = ctx.cena.falas[indice];
      const { arquivo, duracao } = audios.get(texto);
      if (ensaio) {
        await acao?.();
        // Espera a aproximação do quadro terminar antes de fotografar.
        await esperar(2600);
        falasGravadas.push({ cena: ctx.cena.id, duracao, texto });
        const nome = `${String(falasGravadas.length).padStart(2, '0')}-${ctx.cena.id}.png`;
        await page.screenshot({ path: path.join(PASTA_DO_ENSAIO, nome) });
        return;
      }
      falasGravadas.push({ cena: ctx.cena.id, inicio: gravador.agora(), duracao, texto, arquivo });
      await Promise.all([acao?.(), esperar(duracao * 1000)]);
      await esperar(550);
    },

    documentosDoMongo: async () => (comDocker ? documentosAoVivo() : documentosDaEvidencia()),

    /** Tela Nitro: informa o token, escreve a consulta e executa. */
    async graphql(indiceDaFala) {
      const atual = await ctx.ambiente();
      const login = await api(atual.baseUrl, 'POST', '/api/usuario/login',
        { email: atual.admin.email, password: atual.admin.password });
      await semearCatalogo(atual, login.dados.token);

      await page.goto(`${atual.baseUrl}/graphql-ui/`);
      await gravador.armar();
      await ctx.narrar(indiceDaFala, async () => {
        await page.getByRole('button', { name: 'Create Document' }).click();
        await page.getByRole('button', { name: 'Connection Settings' }).click();
        const janela = page.getByRole('dialog');
        await janela.getByText('Authorization', { exact: true }).click();
        await page.waitForTimeout(500);
        await janela.locator('select').selectOption({ label: 'Bearer' });
        await janela.getByPlaceholder('Enter a token here').fill(login.dados.token);
        await page.waitForTimeout(600);
        await janela.getByRole('button', { name: 'Apply' }).click();
        await page.waitForTimeout(800);
        // O esquema pedido antes do token foi recusado; a tela só o pede de novo quando mandada.
        const disponivel = page.getByText('Schema available');
        if (!(await disponivel.isVisible())) await page.getByRole('button', { name: /Reload Schema/ }).click();
        await disponivel.waitFor();
        await page.locator('.monaco-editor .view-lines').first().click();
        await page.keyboard.type('{ games(genre: "RPG", pageSize: 3) { totalItems items { name price currentPrice } } }',
          { delay: 35 });
        // A tela leva um instante para registrar o texto digitado.
        await page.waitForTimeout(800);
        await page.getByRole('button', { name: /^Format Document/ }).click();
        await page.waitForTimeout(1500);
        const resposta = page.waitForResponse((r) => r.url().endsWith('/graphql') && r.request().method() === 'POST');
        await page.getByRole('button', { name: /^Run Operation/ }).click();
        const corpo = await (await resposta).text();
        if (!corpo.includes('"currentPrice"')) throw new Error(`a consulta GraphQL não trouxe jogos: ${corpo.slice(0, 200)}`);
        // Tira o ponteiro de cima do botão para a dica dele sumir.
        await page.mouse.move(1300, 700);
      });
      await page.waitForTimeout(2500);
    },

    /**
     * Roda o perfil de demonstração do k6 e mostra o Grafana enquanto ele acontece. As falas
     * cobrem as esperas: uma toca enquanto o teste sobe, e as finais enquanto ele termina.
     */
    async cargaAoVivo({ enquantoSobe, noPainel, noPico, enquantoTermina }) {
      await ctx.pararAmbiente();
      const senha = senhaForte();
      senhaDoPainel = senha;
      const registro = path.join(PASTA, 'carga-do-video.log');
      const saida = fs.createWriteStream(registro);
      // A foto do painel ao fim do teste só alongaria a espera.
      const teste = spawn('node', [path.join(__dirname, '..', 'carga.js'), 'demonstracao', '--manter-grafana', '--sem-foto',
        '--rotulo=video'], { cwd: path.join(RAIZ, 'tools'), env: { ...process.env, GF_SECURITY_ADMIN_PASSWORD: senha } });
      let texto = '';
      teste.stdout.on('data', (d) => { texto += d; saida.write(d); });
      teste.stderr.on('data', (d) => saida.write(d));
      let terminou = false;
      const fim = new Promise((resolve) => teste.once('exit', (codigo) => { terminou = true; resolve(codigo); }));
      let inicioDoK6 = 0;
      const k6Comecou = (async () => {
        for (let i = 0; i < 1200 && !terminou && !texto.includes('k6 em execução'); i++) await esperar(250);
        if (!texto.includes('k6 em execução')) throw new Error(`o k6 não começou; veja ${registro}`);
        inicioDoK6 = Date.now();
      })();
      // O erro é tratado onde a promessa é aguardada, abaixo.
      k6Comecou.catch(() => {});
      /** Espera até que o k6 esteja rodando há `segundos`. */
      const k6HaPeloMenos = (segundos) => esperar(Math.max(0, inicioDoK6 + segundos * 1000 - Date.now()));

      try {
        await ctx.mostrar(P.codigo('Teste de carga com k6', 'node fase1/carga.js demonstracao --grafana',
          ler('tools/fase1/carga/roteiro-k6.js').split('\n').slice(-18).join('\n'), { fonte: 21 }));
        await enquantoSobe();
        await k6Comecou;
        // Alguns segundos de rampa, para o painel já abrir com dados.
        await k6HaPeloMenos(20);
        const entrada = await page.context().request.post(`${GRAFANA}/login`, { data: { user: 'admin', password: senha } });
        if (!entrada.ok()) throw new Error(`o Grafana recusou o login (${entrada.status()})`);
        await page.goto(`${GRAFANA}/d/fcg-carga?orgId=1&kiosk&theme=light&from=now-90s&to=now&refresh=5s`);
        await gravador.armar();
        await page.getByText('Memória da API').first().waitFor({ timeout: 30000 });
        // Os dados chegam depois dos títulos: a fala só começa com todos os quadros preenchidos.
        await page.waitForFunction(() => !document.body.innerText.includes('No data'), null, { timeout: 30000 });
        if (ensaio) console.log(`   painel com dados aos ${Math.round((Date.now() - inicioDoK6) / 1000)} s de k6`);
        await noPainel();
        // A rampa chega aos 50 usuários perto dos 50 s: a fala sobre ela vem pouco antes.
        await k6HaPeloMenos(48);
        await noPico();
        await k6HaPeloMenos(62);
        if (ensaio) await page.screenshot({ path: path.join(PASTA_DO_ENSAIO, 'painel-no-pico.png') });
        await enquantoTermina();
        const codigo = await fim;
        if (codigo !== 0) throw new Error(`o teste de carga falhou (código ${codigo}); veja ${registro}`);
      } finally {
        await fim;
        saida.end();
      }
    },

    /**
     * Derruba o Prometheus e o Grafana, se a cena de carga os subiu. Fica para depois da gravação:
     * o comando trava o processo por alguns segundos.
     */
    desligarPainel() {
      if (!senhaDoPainel) return;
      try {
        execFileSync('docker', ['compose', '-f', path.join(RAIZ, 'docker-compose.carga.yml'), 'down'],
          { stdio: 'ignore', env: { ...process.env, GF_SECURITY_ADMIN_PASSWORD: senhaDoPainel } });
        senhaDoPainel = null;
      } catch (erro) {
        // Não pode substituir o erro que interrompeu a gravação.
        console.error(`Os contêineres do painel continuam no ar: ${erro.message.split('\n')[0]}`);
      }
    },
  };

  return ctx;
}

async function main() {
  fs.mkdirSync(PASTA, { recursive: true });
  const entrega = JSON.parse(fs.readFileSync(path.join(__dirname, '..', 'entrega.json'), 'utf8'));
  console.log('== materiais');
  const materiais = coletar(PASTA, { comMongo: comDocker, reaproveitar });
  const todas = montarRoteiro({ materiais, entrega, comDocker });
  const cenas = filtro.length ? todas.filter((c) => filtro.includes(c.id)) : todas;
  if (cenas.length !== (filtro.length || todas.length)) throw new Error(`cenas disponíveis: ${todas.map((c) => c.id)}`);

  console.log('== narração');
  const audios = sintetizar(cenas.flatMap((c) => c.falas.map((f) => f.texto)), path.join(PASTA, 'audio'));

  console.log('== gravação');
  const navegador = await chromium.launch();
  const page = await navegador.newPage({ viewport: { width: 1920, height: 1080 }, locale: 'pt-BR' });
  page.setDefaultTimeout(30000);
  // O Swagger e a tela do GraphQL são ampliados para a leitura no vídeo.
  await page.addInitScript(() => addEventListener('DOMContentLoaded', () => {
    if (location.pathname.startsWith('/swagger')) document.documentElement.style.zoom = '1.35';
    if (location.pathname.startsWith('/graphql-ui')) document.documentElement.style.zoom = '1.25';
  }));

  const gravador = new Gravador(PASTA);
  const ctx = criarContexto(page, gravador, audios);
  try {
    // A API de demonstração sobe antes de a gravação começar, para a cena não ficar parada.
    if (cenas.some((c) => ['persistencia', 'swagger'].includes(c.id))) await ctx.ambiente();
    await ctx.mostrar(P.capa('FIAP Cloud Games', 'Tech Challenge, Fase 1', []));
    if (ensaio) {
      fs.rmSync(PASTA_DO_ENSAIO, { recursive: true, force: true });
      fs.mkdirSync(PASTA_DO_ENSAIO, { recursive: true });
    } else {
      await gravador.iniciar(page);
    }
    // Cenas que dependem de outra, quando gravadas sozinhas.
    if (filtro.length && filtro.includes('erros') && !filtro.includes('swagger')) {
      throw new Error('a cena "erros" usa o resultado da cena "swagger"');
    }
    for (const cena of cenas) {
      console.log(`   cena: ${cena.titulo}${ensaio ? '' : ` (${Math.round(gravador.agora())} s)`}`);
      ctx.cena = cena;
      await cena.executar(ctx);
    }
    if (!ensaio) {
      await esperar(1500);
      await gravador.parar();
    }
  } catch (erro) {
    await page.screenshot({ path: path.join(PASTA, 'falha.png') }).catch(() => {});
    throw erro;
  } finally {
    await navegador.close();
    await ctx.pararAmbiente();
    ctx.desligarPainel();
  }

  if (ensaio) {
    console.log(`
${ctx.falasGravadas.length} telas em ${PASTA_DO_ENSAIO}`);
    return;
  }

  console.log('== montagem');
  const completo = !filtro.length;
  const destino = completo ? path.join(RAIZ, 'docs', 'videos') : path.join(PASTA, 'parcial');
  fs.mkdirSync(destino, { recursive: true });
  const video = path.join(destino, 'FCG_FASE1.mp4');
  const trilha = path.join(PASTA, 'trilha.wav');
  montarTrilha(ctx.falasGravadas, gravador.duracao, trilha);
  gravador.montar(trilha, video);
  fs.writeFileSync(video.replace(/\.mp4$/, '.srt'), legendas(ctx.falasGravadas));
  if (completo) {
    const pastaDoRoteiro = path.join(RAIZ, 'docs', 'fase-1', 'video');
    fs.mkdirSync(pastaDoRoteiro, { recursive: true });
    fs.writeFileSync(path.join(pastaDoRoteiro, 'ROTEIRO.md'), roteiroEmMarkdown(todas, ctx.falasGravadas));
  }

  const segundos = duracaoDoVideo(video);
  console.log(`\n${video}\n${Math.floor(segundos / 60)} min ${Math.round(segundos % 60)} s; ` +
    `${ctx.falasGravadas.length} falas; ${gravador.quadros.length} quadros`);
  if (segundos >= LIMITE_EM_SEGUNDOS) throw new Error('o vídeo passou de 15 minutos');
}

main().catch((erro) => {
  console.error(erro.message);
  process.exitCode = 1;
});
