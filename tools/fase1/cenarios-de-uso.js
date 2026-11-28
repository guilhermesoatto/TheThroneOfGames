'use strict';

/**
 * Os 15 passos da seção 7 do plano. Cada um recebe o contexto e devolve o que observou, em uma
 * frase. Um status diferente do esperado interrompe o roteiro.
 */

const { senhaForte } = require('./ambiente');

function conferir(condicao, mensagem) {
  if (!condicao) throw new Error(mensagem);
}

function status(resposta, esperado) {
  conferir(resposta.status === esperado,
    `esperado ${esperado}, veio ${resposta.status}: ${JSON.stringify(resposta.dados)}`);
  return resposta;
}

const PRE_CADASTRO = '/api/usuario/pre-register';
const ATIVACAO = '/api/usuario/activate';
const LOGIN = '/api/usuario/login';
const JOGOS_ADMIN = '/api/admin/game';
const USUARIOS = '/api/admin/user-management';

const cadastrar = (ui, corpo) => ui.executar('post', PRE_CADASTRO, { corpo });
const ativar = (ui, token) => ui.executar('post', ATIVACAO, { parametros: { activationToken: token } });
const entrar = (ui, conta) =>
  ui.executar('post', LOGIN, { corpo: { email: conta.email, password: conta.password } });

function novoContexto(ui, ambiente) {
  const sufixo = Date.now().toString(36);
  const conta = (nome, apelido) =>
    ({ name: nome, email: `${apelido}.${sufixo}@fcg.local`, password: senhaForte() });

  return {
    ui,
    ambiente,
    sufixo,
    admin: ambiente.admin,
    ana: conta('Ana Souza', 'ana'),
    intruso: conta('Caio Prado', 'caio'),
    nomeDoJogo: `Crônicas do Trono ${sufixo}`,
  };
}

const CENARIOS = [
  {
    titulo: 'Cadastro com e-mail inválido',
    esperado: '400',
    async executar({ ui, ana }) {
      const r = status(await cadastrar(ui, { ...ana, email: 'ana-sem-arroba' }), 400);
      return `400: ${r.dados.title}`;
    },
  },
  {
    titulo: 'Cadastro com senha fraca',
    esperado: '400',
    async executar({ ui, ana }) {
      const r = status(await cadastrar(ui, { ...ana, password: '12345678' }), 400);
      return `400: ${r.dados.title}`;
    },
  },
  {
    titulo: 'Cadastro tentando enviar o perfil Admin',
    esperado: 'conta criada como User',
    async executar({ ui, intruso }) {
      const criado = status(await cadastrar(ui, { ...intruso, role: 'Admin' }), 200);
      status(await ativar(ui, criado.dados.activationToken), 200);
      const r = status(await entrar(ui, intruso), 200);
      conferir(r.dados.role === 'User', `o perfil ficou ${r.dados.role}`);
      return 'conta criada como User; o campo role foi ignorado';
    },
  },
  {
    titulo: 'Cadastro válido',
    esperado: '200 com o token de ativação',
    async executar(contexto) {
      const r = status(await cadastrar(contexto.ui, contexto.ana), 200);
      contexto.tokenDeAtivacao = r.dados.activationToken;
      conferir(contexto.tokenDeAtivacao, 'o cadastro não devolveu o token de ativação');
      return '200; a conta fica pendente até a ativação';
    },
  },
  {
    titulo: 'Mesmo e-mail de novo, em maiúsculas',
    esperado: '409',
    async executar({ ui, ana }) {
      const r = status(await cadastrar(ui, { ...ana, email: ana.email.toUpperCase() }), 409);
      return `409: ${r.dados.title}`;
    },
  },
  {
    titulo: 'Login antes de ativar',
    esperado: '401',
    async executar({ ui, ana }) {
      const r = status(await entrar(ui, ana), 401);
      return `401: ${r.dados.title}`;
    },
  },
  {
    titulo: 'Ativar a conta e reutilizar o token',
    esperado: '200 e depois 400',
    async executar({ ui, tokenDeAtivacao }) {
      status(await ativar(ui, tokenDeAtivacao), 200);
      status(await ativar(ui, tokenDeAtivacao), 400);
      return '200 na primeira vez e 400 na segunda';
    },
  },
  {
    titulo: 'Login e Authorize',
    esperado: '200 com JWT',
    async executar(contexto) {
      const r = status(await entrar(contexto.ui, contexto.ana), 200);
      contexto.jwtDaAna = r.dados.token;
      await contexto.ui.autorizar(contexto.jwtDaAna);
      return `200 com JWT, perfil ${r.dados.role}`;
    },
  },
  {
    titulo: 'Rota de administrador sem token e com perfil User',
    esperado: '401 e 403',
    async executar({ ui, jwtDaAna }) {
      await ui.sair();
      status(await ui.executar('get', JOGOS_ADMIN), 401);
      await ui.autorizar(jwtDaAna);
      status(await ui.executar('get', JOGOS_ADMIN), 403);
      return '401 sem token e 403 com o token de um usuário comum';
    },
  },
  {
    titulo: 'Admin cadastra um jogo e tenta um preço negativo',
    esperado: '201 e 400',
    async executar(contexto) {
      const { ui, admin, nomeDoJogo, sufixo } = contexto;
      contexto.jwtDoAdmin = status(await entrar(ui, admin), 200).dados.token;
      await ui.autorizar(contexto.jwtDoAdmin);
      const jogo = {
        name: nomeDoJogo, genre: 'RPG', price: 199.9, supplier: 'Estúdio Norte',
        description: 'RPG de mundo aberto.',
      };
      contexto.jogoId = status(await ui.executar('post', JOGOS_ADMIN, { corpo: jogo }), 201).dados.id;
      const r = status(await ui.executar('post', JOGOS_ADMIN,
        { corpo: { ...jogo, name: `Preço negativo ${sufixo}`, price: -10 } }), 400);
      return `201 no jogo de R$ 199,90 e 400 no preço negativo: ${r.dados.title}`;
    },
  },
  {
    titulo: 'Admin cria uma promoção por categoria',
    esperado: '201',
    async executar({ ui, sufixo }) {
      const dia = 24 * 60 * 60 * 1000;
      const r = status(await ui.executar('post', '/api/admin/promotion', {
        corpo: {
          title: `Semana do RPG ${sufixo}`, discountPercent: 20,
          startsAt: new Date(Date.now() - dia).toISOString(),
          endsAt: new Date(Date.now() + 7 * dia).toISOString(),
          categories: ['RPG'], suppliers: [], gameIds: [],
        },
      }), 201);
      conferir(r.dados.isActive, 'a promoção deveria estar vigente');
      return '201; 20% em todos os jogos de RPG, já vigente';
    },
  },
  {
    titulo: 'Usuária vê o preço promocional, adquire e tenta de novo',
    esperado: '201 e 409',
    async executar(contexto) {
      const { ui, jwtDaAna, jogoId, sufixo } = contexto;
      await ui.autorizar(jwtDaAna);
      const catalogo = status(await ui.executar('get', '/api/game', { parametros: { search: sufixo } }), 200);
      const jogo = catalogo.dados.items.find((item) => item.id === jogoId);
      conferir(jogo && jogo.currentPrice === 159.92 && jogo.discountPercent === 20,
        `preço vigente inesperado: ${JSON.stringify(jogo)}`);

      const rota = '/api/library/{gameId}';
      const compra = status(await ui.executar('post', rota, { parametros: { gameId: jogoId } }), 201);
      conferir(compra.dados.pricePaid === 159.92, `preço pago inesperado: ${compra.dados.pricePaid}`);
      const repetida = status(await ui.executar('post', rota, { parametros: { gameId: jogoId } }), 409);
      contexto.erroParaOLog = repetida;
      return `de R$ 199,90 por R$ 159,92; 201 na aquisição e 409 na repetição (${repetida.dados.code})`;
    },
  },
  {
    titulo: 'Usuária consulta a biblioteca',
    esperado: '200 com o jogo',
    async executar({ ui, jogoId }) {
      const r = status(await ui.executar('get', '/api/library'), 200);
      conferir(r.dados.length === 1 && r.dados[0].gameId === jogoId, 'a biblioteca não tem só o jogo adquirido');
      return '200; um jogo, com o preço pago de R$ 159,92';
    },
  },
  {
    titulo: 'Admin desativa a usuária, que tenta entrar e se reativar',
    esperado: '401 no login e 400 na reativação',
    async executar({ ui, ana, jwtDoAdmin, tokenDeAtivacao }) {
      await ui.autorizar(jwtDoAdmin);
      const usuarios = status(await ui.executar('get', USUARIOS), 200).dados;
      const alvo = usuarios.find((u) => u.email === ana.email);
      conferir(alvo, 'a usuária não apareceu na lista');
      status(await ui.executar('post', `${USUARIOS}/{id}/disable`, { parametros: { id: alvo.id } }), 200);
      await ui.sair();
      status(await entrar(ui, ana), 401);
      status(await ativar(ui, tokenDeAtivacao), 400);
      return '401 no login e 400 na tentativa de reativação';
    },
  },
  {
    titulo: 'Localizar no log o correlation id de uma resposta de erro',
    esperado: 'log correspondente',
    async executar(contexto) {
      const { ambiente, erroParaOLog } = contexto;
      const id = erroParaOLog.correlationId;
      conferir(id && erroParaOLog.dados.correlationId === id,
        'o cabeçalho x-correlation-id e o corpo do erro não coincidem');

      let resumo;
      for (let tentativa = 0; tentativa < 20 && !resumo; tentativa++) {
        resumo = ambiente.linhasDeLog()
          .filter((linha) => linha.startsWith('{') && linha.includes(id))
          .map((linha) => JSON.parse(linha))
          .find((evento) => evento.CorrelationId === id && evento.StatusCode !== undefined);
        if (!resumo) await new Promise((resolve) => setTimeout(resolve, 250));
      }
      conferir(resumo, `nenhum registro no log com o correlation id ${id}`);
      conferir(resumo.StatusCode === 409, `o log registrou ${resumo.StatusCode}`);
      conferir(resumo.UserId && resumo.TraceId, 'o registro não tem o ID de quem pediu e o traceId');
      contexto.linhaDoLog = resumo;
      return `o log tem a requisição ${id}, com status 409 e o ID de quem pediu`;
    },
  },
];

module.exports = { CENARIOS, novoContexto };
