// Roteiro de carga da seção 8 do plano. Executado por ../carga.js, que sobe a API e passa as
// variáveis BASE_URL, PERFIL, ADMIN_EMAIL, ADMIN_PASSWORD, SENHA_DE_CARGA e RESUMO_JSON.
import http from 'k6/http';
import exec from 'k6/execution';
import { check, sleep } from 'k6';

const BASE = __ENV.BASE_URL;
const PERFIL = __ENV.PERFIL || 'smoke';
const SENHA = __ENV.SENHA_DE_CARGA;
const TOTAL_DE_JOGOS = 100;
// A comparação de consultas usa bibliotecas grandes, para a diferença aparecer acima do ruído.
const JOGOS_POR_BIBLIOTECA = PERFIL === 'biblioteca' ? 50 : 5;
const GENEROS = ['RPG', 'Ação', 'Corrida', 'Estratégia', 'Esporte'];
const FORNECEDORES = ['Estúdio Norte', 'Estúdio Sul', 'Aurora Games', 'Forja Digital'];

const degraus = (alvos, subida, patamar) =>
  alvos.flatMap((alvo) => [{ duration: subida, target: alvo }, { duration: patamar, target: alvo }]);

const rampa = (stages) => ({ executor: 'ramping-vus', startVUs: 0, stages, gracefulRampDown: '10s' });

const PERFIS = {
  smoke: { executor: 'constant-vus', vus: 1, duration: '30s' },
  carga: rampa([{ duration: '1m', target: 50 }, { duration: '3m', target: 50 }, { duration: '1m', target: 0 }]),
  estresse: rampa(degraus([50, 100, 150, 200, 250, 300], '20s', '60s')),
  pico: rampa([
    { duration: '5s', target: 10 }, { duration: '25s', target: 10 }, { duration: '10s', target: 200 },
    { duration: '30s', target: 200 }, { duration: '10s', target: 10 }, { duration: '40s', target: 10 },
  ]),
  demonstracao: rampa([{ duration: '45s', target: 50 }, { duration: '45s', target: 50 }]),
  concorrencia: { executor: 'per-vu-iterations', vus: 1, iterations: 10, maxDuration: '2m' },
  // Só a consulta da biblioteca, sem pausas, para comparar implementações.
  biblioteca: { executor: 'constant-vus', vus: 20, duration: '60s' },
};

if (!PERFIS[PERFIL]) throw new Error(`perfil desconhecido: ${PERFIL}`);

// Os limites olham só o cenário de uso; a preparação da massa de dados fica de fora.
const limitesDaComparacao = {
  'http_req_failed{scenario:uso}': ['rate<0.01'],
  'checks{scenario:uso}': ['rate>0.99'],
  'http_req_duration{name:GET /api/library}': ['max>=0'],
  'http_reqs{scenario:uso}': ['count>=0'],
};

const limites = PERFIL === 'concorrencia'
  ? { 'checks{scenario:uso}': ['rate==1'] }
  : PERFIL === 'biblioteca' ? limitesDaComparacao : {
    'http_req_failed{scenario:uso}': ['rate<0.01'],
    'checks{scenario:uso}': ['rate>0.99'],
    'http_req_duration{tipo:leitura}': ['p(95)<300'],
    'http_req_duration{tipo:aquisicao}': ['p(95)<500'],
    'http_req_duration{tipo:login}': ['p(95)<800'],
    // Sem meta: a linha só faz o k6 separar estes números no resumo.
    'http_req_duration{tipo:cadastro}': ['max>=0'],
    'http_req_duration{name:GET /api/library}': ['max>=0'],
    'http_req_duration{name:GET /api/library/available}': ['max>=0'],
    'http_req_duration{name:GET /api/game}': ['max>=0'],
    'http_reqs{scenario:uso}': ['count>=0'],
  };

export const options = {
  scenarios: { uso: PERFIS[PERFIL] },
  thresholds: limites,
  setupTimeout: '5m',
  // A disputa precisa dos 20 pedidos ao mesmo tempo; o padrão do k6 é 6 por host.
  batch: 20,
  batchPerHost: 20,
  summaryTrendStats: ['avg', 'med', 'p(90)', 'p(95)', 'p(99)', 'max'],
};

function parametros(token, tags = {}, esperados) {
  const headers = { 'Content-Type': 'application/json' };
  if (token) headers.Authorization = `Bearer ${token}`;
  const saida = { headers, tags };
  if (esperados) saida.responseCallback = http.expectedStatuses(...esperados);
  return saida;
}

const post = (rota, corpo, token, tags, esperados) =>
  http.post(`${BASE}${rota}`, corpo === null ? null : JSON.stringify(corpo), parametros(token, tags, esperados));

const obter = (rota, token, tags) => http.get(`${BASE}${rota}`, parametros(token, tags));

function exigir(resposta, status, acao) {
  if (resposta.status !== status) {
    throw new Error(`preparação: ${acao} devolveu ${resposta.status}: ${resposta.body}`);
  }
  return resposta;
}

function entrarComo(email, password, tags) {
  return post('/api/usuario/login', { email, password }, null, tags);
}

function emLotes(pedidos, tamanho, status, acao) {
  const respostas = [];
  for (let i = 0; i < pedidos.length; i += tamanho) {
    for (const resposta of http.batch(pedidos.slice(i, i + tamanho))) {
      respostas.push(exigir(resposta, status, acao));
    }
  }
  return respostas;
}

const pedido = (metodo, rota, corpo, token) =>
  [metodo, `${BASE}${rota}`, corpo === null ? null : JSON.stringify(corpo),
    parametros(token, { tipo: 'preparacao', name: 'preparacao' })];

/** Massa de dados: jogos, promoções, usuários já com sessão e bibliotecas preenchidas. */
export function setup() {
  const preparo = { tipo: 'preparacao', name: 'preparacao' };
  const admin = exigir(entrarComo(__ENV.ADMIN_EMAIL, __ENV.ADMIN_PASSWORD, preparo), 200, 'login do admin')
    .json('token');

  const jogos = emLotes(Array.from({ length: TOTAL_DE_JOGOS }, (_, i) => pedido('POST', '/api/admin/game', {
    name: `Jogo de carga ${i + 1}`,
    genre: GENEROS[i % GENEROS.length],
    supplier: FORNECEDORES[i % FORNECEDORES.length],
    price: 20 + (i % 28) * 10 + 0.9,
    description: 'Criado para o teste de carga.',
  }, admin)), 10, 201, 'cadastro de jogo').map((r) => r.json('id'));

  const dia = 24 * 60 * 60 * 1000;
  const vigencia = {
    startsAt: new Date(Date.now() - dia).toISOString(),
    endsAt: new Date(Date.now() + dia).toISOString(),
  };
  for (const promocao of [
    { title: 'Carga: RPG', discountPercent: 20, categories: ['RPG'] },
    { title: 'Carga: Aurora', discountPercent: 35, suppliers: ['Aurora Games'] },
    { title: 'Carga: seleção', discountPercent: 50, gameIds: jogos.slice(0, 10) },
  ]) {
    exigir(post('/api/admin/promotion', { ...promocao, ...vigencia }, admin, preparo), 201, 'promoção');
  }

  if (PERFIL === 'concorrencia') {
    const email = 'disputa@carga.local';
    exigir(post('/api/admin/user-management', { name: 'Disputa', email, password: SENHA, role: 'User' }, admin,
      preparo), 201, 'usuário da disputa');
    return { admin, jogos, usuarios: [{ email, token: exigir(entrarComo(email, SENHA, preparo), 200, 'login').json('token') }] };
  }

  const quantos = Number(__ENV.USUARIOS || { smoke: 5, biblioteca: 40 }[PERFIL] || 300);
  const emails = Array.from({ length: quantos }, (_, i) => `jogador${i + 1}@carga.local`);
  emLotes(emails.map((email, i) => pedido('POST', '/api/admin/user-management',
    { name: `Jogador ${i + 1}`, email, password: SENHA, role: 'User' }, admin)), 10, 201, 'cadastro de usuário');
  const usuarios = emLotes(emails.map((email) => pedido('POST', '/api/usuario/login', { email, password: SENHA }, null)),
    10, 200, 'login').map((r, i) => ({ email: emails[i], token: r.json('token') }));

  const aquisicoes = [];
  usuarios.forEach((usuario, u) => {
    for (let j = 0; j < JOGOS_POR_BIBLIOTECA; j++) {
      aquisicoes.push(pedido('POST', `/api/library/${jogos[(u * 7 + j * 13) % jogos.length]}`, null, usuario.token));
    }
  });
  emLotes(aquisicoes, 20, 201, 'aquisição inicial');

  return { admin, jogos, usuarios };
}

const sortear = (lista) => lista[Math.floor(Math.random() * lista.length)];

function conferirStatus(resposta, aceitos) {
  check(resposta, { [`status esperado (${aceitos.join(' ou ')})`]: (r) => aceitos.includes(r.status) });
}

function catalogo(usuario) {
  const filtros = sortear([
    `page=${1 + Math.floor(Math.random() * 5)}&pageSize=20`,
    `genre=${encodeURIComponent(sortear(GENEROS))}`,
    `search=carga%20${1 + Math.floor(Math.random() * 9)}`,
    `supplier=${encodeURIComponent(sortear(FORNECEDORES))}&pageSize=10`,
  ]);
  conferirStatus(obter(`/api/game?${filtros}`, usuario.token, { tipo: 'leitura', name: 'GET /api/game' }), [200]);
}

function biblioteca(usuario) {
  const rota = Math.random() < 0.7 ? '/api/library' : '/api/library/available';
  conferirStatus(obter(rota, usuario.token, { tipo: 'leitura', name: `GET ${rota}` }), [200]);
}

function adquirir(usuario, dados) {
  // 409 é a resposta correta para quem já tem o jogo: não conta como falha.
  const resposta = post(`/api/library/${sortear(dados.jogos)}`, null, usuario.token,
    { tipo: 'aquisicao', name: 'POST /api/library/{gameId}' }, [201, 409]);
  conferirStatus(resposta, [201, 409]);
}

function entrar(usuario) {
  conferirStatus(entrarComo(usuario.email, SENHA, { tipo: 'login', name: 'POST /api/usuario/login' }), [200]);
}

function cadastrarEAtivar() {
  const email = `novo-${exec.vu.idInTest}-${exec.vu.iterationInScenario}-${Date.now()}@carga.local`;
  const criado = post('/api/usuario/pre-register', { name: 'Novo jogador', email, password: SENHA }, null,
    { tipo: 'cadastro', name: 'POST /api/usuario/pre-register' });
  conferirStatus(criado, [200]);
  if (criado.status !== 200) return;

  const ativado = post(`/api/usuario/activate?activationToken=${criado.json('activationToken')}`, null, null,
    { tipo: 'cadastro', name: 'POST /api/usuario/activate' });
  conferirStatus(ativado, [200]);
}

/** Vinte pedidos iguais e simultâneos para um jogo novo: um é aceito e os outros recebem 409. */
function disputar(dados) {
  const criado = post('/api/admin/game', {
    name: `Disputado ${exec.scenario.iterationInTest + 1}`, genre: 'Ação', price: 50,
  }, dados.admin, { tipo: 'preparacao' });
  conferirStatus(criado, [201]);

  const iguais = Array.from({ length: 20 }, () => ['POST', `${BASE}/api/library/${criado.json('id')}`, null,
    parametros(dados.usuarios[0].token, { tipo: 'aquisicao', name: 'POST /api/library/{gameId}' }, [201, 409])]);
  const status = http.batch(iguais).map((r) => r.status);

  check(status, {
    'exatamente uma aquisição': (s) => s.filter((x) => x === 201).length === 1,
    'as outras 19 recebem 409': (s) => s.filter((x) => x === 409).length === 19,
  });
}

// Mistura do plano: 60% catálogo, 20% biblioteca, 10% aquisição, 7% login, 3% cadastro e ativação.
export default function (dados) {
  if (PERFIL === 'concorrencia') {
    disputar(dados);
    return;
  }

  const usuario = dados.usuarios[(exec.vu.idInTest - 1) % dados.usuarios.length];
  if (PERFIL === 'biblioteca') {
    conferirStatus(obter('/api/library', usuario.token, { tipo: 'leitura', name: 'GET /api/library' }), [200]);
    return;
  }

  const sorteio = Math.random();
  if (sorteio < 0.6) catalogo(usuario);
  else if (sorteio < 0.8) biblioteca(usuario);
  else if (sorteio < 0.9) adquirir(usuario, dados);
  else if (sorteio < 0.97) entrar(usuario);
  else cadastrarEAtivar();

  sleep(0.5 + Math.random());
}

export function handleSummary(dados) {
  // setup_data traz os tokens da massa de dados: não vai para o arquivo.
  const { setup_data: _, ...resumo } = dados;
  return { [__ENV.RESUMO_JSON]: JSON.stringify(resumo, null, 2) };
}
