'use strict';

/**
 * Roteiro do vídeo da Fase 1: a fonte única das cenas, das falas e do que a tela mostra. Daqui
 * saem a narração, as legendas e o texto para uma narração humana.
 */

const fs = require('node:fs');
const path = require('node:path');
const P = require('./paginas');
const { trecho, ler } = require('./materiais');
const { RAIZ } = require('../ambiente');
const { CENARIOS, novoContexto } = require('../cenarios-de-uso');

const diagrama = (nome) => path.join(RAIZ, 'docs', 'fase-1', 'ddd', 'diagramas', `${nome}.png`);
const fala = (mostra, texto) => ({ mostra, texto });
const inteiro = (n) => Math.floor(n);

/** Linhas de uma tabela Markdown da linguagem ubíqua, escolhidas pelo termo. */
function termos(lista) {
  const linhas = ler('docs/fase-1/ddd/linguagem-ubiqua.md').split('\n').filter((l) => l.startsWith('|'));
  return lista.map((termo) => {
    const linha = linhas.find((l) => l.split('|')[1].trim() === termo);
    if (!linha) throw new Error(`termo ausente da linguagem ubíqua: ${termo}`);
    return linha.split('|').slice(1, 4).map((c) => c.trim().replace(/`/g, ''));
  });
}

async function quadro(ctx, titulo, subtitulo, arquivo, regiao) {
  await ctx.mostrar(P.quadro(titulo, subtitulo, diagrama(arquivo)));
  await P.focar(ctx.page, regiao, true);
}

/** Percorre um quadro grande: cada passo espera os milissegundos dados e aproxima a região. */
async function passear(page, passos) {
  for (const [espera, regiao] of passos) {
    await page.waitForTimeout(espera);
    await P.focar(page, regiao);
  }
}

const COLUNAS_DA_CARGA = ['Perfil', 'VUs (máx.)', 'Pedidos', 'Falhas', 'p95 leitura', 'p95 aquisição', 'Duplicatas', '5xx'];
const NOMES_DOS_PERFIS = { carga: 'carga', estresse: 'estresse', pico: 'pico', demonstracao: 'demonstração' };

/** As linhas da rodada feita com o código da entrega, que a evidência rotula como "entrega". */
function rodadaDaEntrega({ cabecalho, linhas }) {
  const indices = COLUNAS_DA_CARGA.map((c) => cabecalho.indexOf(c));
  return Object.entries(NOMES_DOS_PERFIS).map(([perfil, nome]) => {
    const linha = linhas.find((l) => l[0] === `${perfil} (entrega)`);
    if (!linha) throw new Error(`perfil sem resultado na rodada da entrega: ${perfil}`);
    return [nome, ...indices.slice(1).map((i) => linha[i])];
  });
}

/** Troca os rótulos das execuções, como "ef-2", por nomes que se leem na tela. */
function versoesDaConsulta({ linhas }) {
  const nomes = { antes: 'Antes', ef: 'Entity Framework', dapper: 'Dapper' };
  const ordem = Object.keys(nomes);
  const partes = (rotulo) => rotulo.match(/^(.*?)(?:-(\d+))?$/).slice(1);
  return [...linhas]
    .sort((a, b) => ordem.indexOf(partes(a[0])[0]) - ordem.indexOf(partes(b[0])[0]))
    .map(([rotulo, ...resto]) => {
      const [versao, rodada] = partes(rotulo);
      if (!nomes[versao]) throw new Error(`versão de consulta desconhecida: ${rotulo}`);
      const sufixo = versao === 'antes' ? '' : `, ${rodada || 1}ª medição`;
      return [nomes[versao] + sufixo, ...resto];
    });
}

const FALAS_DO_SWAGGER = [
  'Primeiro, um cadastro com e-mail inválido. A API recusa.',
  'Uma senha fraca também é recusada, e a mensagem diz o que falta.',
  'Alguém tenta se cadastrar como administrador. O campo é ignorado, e a conta nasce como usuário comum.',
  'Um cadastro válido fica pendente. Sem envio de e-mail nesta fase, o token de ativação volta na resposta, só na demonstração.',
  'O mesmo e-mail, mesmo em letras maiúsculas, gera conflito.',
  'Antes de ativar a conta, o login é negado.',
  'A conta é ativada, e o mesmo token não funciona de novo.',
  'No login, a API devolve o JWT, que colocamos no botão Authorize.',
  'Uma rota de administrador responde 401 sem token, e 403 para um usuário comum.',
  'O administrador cadastra um jogo. Um preço negativo é recusado.',
  'Depois, cria uma promoção de 20% para a categoria RPG.',
  'A usuária vê o preço com desconto e adquire o jogo. A segunda tentativa é recusada.',
  'Na biblioteca aparece o jogo, com o preço que foi pago.',
  'O administrador desativa a conta. A usuária não entra mais, e o token antigo não a reativa.',
  'Toda resposta de erro traz um correlation id. É com ele que achamos a requisição no log, como veremos a seguir.',
];

function montarRoteiro({ materiais, entrega, comDocker }) {
  const { testes } = materiais;
  const cobertura = Object.fromEntries(testes.cobertura.map((c) => [c.camada, c.percentual]));
  const participantes = entrega.participantes.map((p) => `${p.nome} (Discord: ${p.discord})`).join(', ');
  const linkDoCodigo = `${entrega.repositorio}/tree/${entrega.branch}`;

  return [
    {
      id: 'abertura',
      titulo: 'Abertura',
      falas: [
        fala('Capa', 'Este é o Tech Challenge da fase 1 da FIAP Cloud Games. A plataforma vai vender jogos digitais e gerir servidores de partidas. Nesta fase, fazemos a base: o cadastro de usuários e a biblioteca de jogos adquiridos.'),
        fala('Capa', 'A narração é de uma voz sintética. A entrega é um monólito em .NET 10 com SQL Server. O enunciado cita .NET 8, que saiu de suporte, por isso usamos a versão atual com suporte longo.'),
      ],
      async executar(ctx) {
        await ctx.mostrar(P.capa('FIAP Cloud Games', 'Tech Challenge, Fase 1',
          [`${entrega.grupo}: ${participantes}`, 'Cadastro de usuários e biblioteca de jogos adquiridos',
            'API REST em .NET 10, SQL Server e DDD']));
        await ctx.narrar(0);
        await ctx.narrar(1);
      },
    },
    {
      id: 'ddd',
      titulo: 'Domínio: Event Storming e linguagem ubíqua',
      falas: [
        fala('Event Storming: visão geral', 'O domínio foi modelado com Event Storming. Nesta visão geral, os eventos aparecem em ordem de tempo, em três módulos: identidade e acesso, catálogo e biblioteca.'),
        fala('Criação de usuários, primeira parte', 'Este é o fluxo obrigatório de criação de usuários. O visitante faz o pré-cadastro, e o agregado Usuário aplica as regras: e-mail válido e único, senha forte e perfil sempre de usuário comum.'),
        fala('Criação de usuários, segunda parte', 'Depois vêm a ativação, com um token de uso único, e a autenticação. Os cadastros recusados aparecem como eventos alternativos.'),
        fala('Criação de jogos', 'O segundo fluxo obrigatório é a criação de jogos. Só o administrador cadastra. O nome é único, o preço não tem valor máximo, e um jogo excluído sai do catálogo, mas continua com quem já o adquiriu.'),
        fala('Mapa de contexto', 'No mapa de contexto, os módulos conversam dentro do mesmo processo. O catálogo informa à biblioteca a disponibilidade e o preço. E-mail e pagamento ficam para depois.'),
        fala('Linguagem ubíqua', 'Os quadros, o código e os testes usam a mesma linguagem. As 18 regras de negócio foram revisadas e aprovadas antes da implementação.'),
      ],
      async executar(ctx) {
        await quadro(ctx, 'Event Storming: visão geral', 'Eventos de domínio no tempo', '01-es-big-picture');
        await ctx.narrar(0, () => passear(ctx.page, [
          [3500, { x: 0, y: 0.1, l: 0.6, a: 0.9 }], [5000, { x: 0.4, y: 0.1, l: 0.6, a: 0.9 }],
        ]));
        await quadro(ctx, 'Event Storming: criação de usuários', 'Fluxo obrigatório', '02-es-criacao-de-usuarios');
        await ctx.page.waitForTimeout(1200);
        await ctx.narrar(1, () => P.focar(ctx.page, { x: 0, y: 0.1, l: 0.46, a: 0.56 }));
        await ctx.narrar(2, () => passear(ctx.page, [
          [0, { x: 0.46, y: 0.1, l: 0.35, a: 0.46 }], [5000, { x: 0.11, y: 0.75, l: 0.87, a: 0.17 }],
        ]));
        await quadro(ctx, 'Event Storming: criação de jogos', 'Fluxo obrigatório', '03-es-criacao-de-jogos');
        await ctx.narrar(3, () => passear(ctx.page, [[1500, { x: 0, y: 0.1, l: 1, a: 0.46 }]]));
        await quadro(ctx, 'Mapa de contexto', 'Três módulos em um monólito', '07-mapa-de-contexto');
        await ctx.narrar(4);
        await ctx.mostrar(P.tabela('Linguagem ubíqua', 'docs/fase-1/ddd/linguagem-ubiqua.md',
          ['Termo', 'Significado', 'No código'],
          termos(['Usuário', 'Administrador', 'Pré-cadastro', 'Jogo', 'Fornecedor', 'Catálogo']), { fonte: 26 }));
        await ctx.narrar(5);
      },
    },
    {
      id: 'arquitetura',
      titulo: 'Arquitetura e código',
      falas: [
        fala('Camadas', 'São quatro camadas, e as dependências apontam para dentro. O domínio não conhece banco nem web e não usa nenhum pacote externo. Testes de arquitetura impedem que isso mude.'),
        fala('Agregados', 'São quatro agregados: Usuário, Jogo, Promoção e Biblioteca. Um referencia o outro somente pelo identificador.'),
        fala('Código: pré-cadastro e senha', 'No código, o perfil do cadastro público é fixo, e a senha é um Value Object, que só existe quando cumpre a política. As recusas de negócio voltam como resultado, e não como exceção.'),
        fala('Código: preço vigente e aquisição', 'O preço vigente vem de um serviço de domínio. E a biblioteca recusa um jogo repetido, um jogo indisponível e a aquisição por um administrador.'),
      ],
      async executar(ctx) {
        await quadro(ctx, 'Camadas do monólito', 'API, Infrastructure, Application e Domain', '11-camadas');
        await ctx.narrar(0);
        await quadro(ctx, 'Agregados', 'Estado, comportamentos, regras e eventos', '08-agregados');
        await ctx.narrar(1, () => passear(ctx.page, [[2500, { x: 0, y: 0.08, l: 1, a: 0.52 }]]));
        await ctx.mostrar(P.empilhados('Regras no domínio', 'TheThroneOfGames.Domain', {
          titulo: 'Identidade/Usuario.cs', fonte: 21, destaques: ['PerfilDeAcesso.Usuario'],
          texto: trecho('TheThroneOfGames.Domain/Identidade/Usuario.cs', 'public static Result<Usuario> PreCadastrar'),
        }, {
          titulo: 'Identidade/Senha.cs', fonte: 21, destaques: ['faltando.Add'],
          texto: trecho('TheThroneOfGames.Domain/Identidade/Senha.cs', 'public static Result<Senha> Criar'),
        }));
        await ctx.narrar(2);
        await ctx.mostrar(P.empilhados('Preço e biblioteca', 'TheThroneOfGames.Domain', {
          titulo: 'Catalogo/PoliticaDePreco.cs', fonte: 20,
          texto: trecho('TheThroneOfGames.Domain/Catalogo/PoliticaDePreco.cs', 'public static CotacaoDePreco CalcularPrecoVigente'),
        }, {
          titulo: 'Bibliotecas/Biblioteca.cs', fonte: 20,
          destaques: ['return JogoJaAdquirido', 'return JogoIndisponivel', 'return AdministradorNaoAdquire'],
          texto: trecho('TheThroneOfGames.Domain/Bibliotecas/Biblioteca.cs', 'public Result<ItemDaBiblioteca> Adquirir'),
        }));
        await ctx.narrar(3);
      },
    },
    {
      id: 'persistencia',
      titulo: 'Persistência com Entity Framework Core',
      falas: [
        fala('Mapeamento e migrations', 'A persistência usa Entity Framework Core. O mapeamento fica em classes de configuração, com índice único para o e-mail e para o nome do jogo. As 7 migrations são aplicadas quando a API sobe.'),
        fala('Tabelas do banco desta gravação', 'Estas são as tabelas criadas no banco SQL Server desta gravação.'),
      ],
      async executar(ctx) {
        await ctx.mostrar(P.duasColunas('Entity Framework Core', 'TheThroneOfGames.Infrastructure', {
          titulo: 'Persistence/Configuracoes.cs', fonte: 19, destaques: ['IsUnique'],
          texto: trecho('TheThroneOfGames.Infrastructure/Persistence/Configuracoes.cs', 'internal sealed class UsuarioConfiguration'),
        }, { titulo: 'Migrations', fonte: 20, texto: materiais.migrations.join('\n') }, [2.1, 1]));
        await ctx.narrar(0);
        const ambiente = await ctx.ambiente();
        const consulta = `SET NOCOUNT ON; USE [${ambiente.banco}]; SELECT TABLE_NAME + '|' + STRING_AGG(CAST(COLUMN_NAME AS nvarchar(max)), ', ') WITHIN GROUP (ORDER BY ORDINAL_POSITION) FROM INFORMATION_SCHEMA.COLUMNS GROUP BY TABLE_NAME ORDER BY TABLE_NAME`;
        const tabelas = ambiente.consultar(consulta).split('\n').filter((l) => l.includes('|'))
          .map((l) => l.trim().split('|'));
        await ctx.mostrar(P.tabela('Tabelas criadas pelas migrations', `SQL Server, banco ${ambiente.banco}`,
          ['Tabela', 'Colunas'], tabelas, { fonte: 25 }));
        await ctx.narrar(1);
      },
    },
    {
      id: 'swagger',
      titulo: 'Uso pelo Swagger',
      falas: [
        fala('Swagger UI', 'Agora o uso pelo Swagger. A API roda em Release, num banco novo. Um roteiro automatizado usa a tela como uma pessoa: Try it out, preencher e executar.'),
        ...FALAS_DO_SWAGGER.map((texto, i) => fala(`Passo ${i + 1}: ${CENARIOS[i].titulo}`, texto)),
      ],
      async executar(ctx) {
        const ambiente = await ctx.ambiente();
        const ui = ctx.swagger();
        await ui.abrir();
        await ctx.gravador.armar();
        await ctx.narrar(0);
        const contexto = novoContexto(ui, ambiente);
        for (const [indice, cenario] of CENARIOS.entries()) {
          await ctx.narrar(indice + 1, () => cenario.executar(contexto));
        }
        ctx.memoria.uso = contexto;
      },
    },
    {
      id: 'erros',
      titulo: 'Erros e logs',
      falas: [
        fala('Resposta de erro e linha do log', 'Todos os erros seguem o formato problem+json, com o código da regra, um correlation id e um trace id. No log estruturado, a mesma requisição aparece com o status e o identificador de quem pediu.'),
        fala('Resposta de erro e linha do log', 'Falhas inesperadas passam por um único middleware, que não mostra detalhes internos ao cliente. E o log não leva nome, e-mail, senha nem token.'),
      ],
      async executar(ctx) {
        const { uso } = ctx.memoria;
        const linha = uso?.linhaDoLog || {};
        const campos = ['@t', 'RequestMethod', 'RequestPath', 'StatusCode', 'Elapsed', 'CorrelationId', 'TraceId', 'UserId'];
        const resumo = Object.fromEntries(campos.filter((c) => c in linha).map((c) => [c, linha[c]]));
        await ctx.mostrar(P.duasColunas('Erros e logs', 'A mesma requisição, na resposta e no log', {
          titulo: 'Resposta (application/problem+json)', fonte: 22, destaques: ['correlationId'], quebrar: true,
          texto: JSON.stringify(uso?.erroParaOLog?.dados ?? {}, null, 2),
        }, {
          titulo: 'Log estruturado (JSON)', fonte: 22, destaques: ['CorrelationId'], quebrar: true,
          texto: JSON.stringify(resumo, null, 2),
        }));
        await ctx.narrar(0);
        await ctx.narrar(1);
      },
    },
    {
      id: 'testes',
      titulo: 'Testes, BDD e TDD',
      falas: [
        fala('Resultado dos testes', `Esta é a saída dos testes, executados antes da gravação: ${testes.total} aprovados. Eles cobrem o domínio, os casos de uso, a arquitetura, a API por HTTP e o banco de dados real.`),
        fala('Cobertura por camada', `A cobertura de linhas passa de ${inteiro(Math.min(cobertura.Domain, cobertura.Application))}% no domínio e nos casos de uso, e de ${inteiro(cobertura.API)}% na API.`),
        fala('Cenários BDD', 'A biblioteca foi desenvolvida com BDD. Os cenários, em português, foram escritos antes do código e rodam pela própria API, com o Reqnroll.'),
        fala('Histórico de TDD', 'O TDD aparece no histórico do repositório: primeiro o commit com o teste vermelho, e depois o commit que o deixa verde.'),
      ],
      async executar(ctx) {
        await ctx.mostrar(P.tabela('Testes automatizados', `dotnet test, commit ${materiais.commit}`,
          ['Projeto', 'Resultado'],
          testes.linhas.map((l) => [`TheThroneOfGames.${l.projeto}.Tests`, l.resumo.replace(/ - .*dll.*$/, '')]),
          { fonte: 27 }, testes.comMongo ? '' : 'Nesta gravação, sem os 3 testes do MongoDB.'));
        await ctx.narrar(0);
        await ctx.mostrar(P.tabela('Cobertura de linhas', 'União de todas as suítes, sem as migrations geradas',
          ['Camada', 'Cobertura', 'Linhas cobertas'],
          testes.cobertura.map((c) => [c.camada, `${String(c.percentual).replace('.', ',')}%`, `${c.cobertas} de ${c.total}`]),
          { fonte: 32 }));
        await ctx.narrar(1);
        await ctx.mostrar(P.codigo('BDD: cenários da biblioteca', 'TheThroneOfGames.E2E.Tests/Features/Biblioteca.feature',
          ler('TheThroneOfGames.E2E.Tests/Features/Biblioteca.feature').split('\n').slice(0, 29).join('\n'),
          { fonte: 19 }));
        await ctx.narrar(2);
        await ctx.mostrar(P.codigo('TDD no histórico', 'git log: teste vermelho antes da implementação verde',
          materiais.tdd.slice(-18).join('\n'), { fonte: 21, destaques: ['(vermelho)'] }));
        await ctx.narrar(3);
      },
    },
    {
      id: 'carga',
      titulo: 'Teste de carga',
      falas: [
        fala(comDocker ? 'Código do k6, enquanto o teste sobe' : 'Painel do Grafana', comDocker
          ? 'Para a carga, o k6 simula usuários que navegam pelo catálogo, consultam a biblioteca, adquirem jogos, entram e se cadastram. Este é o perfil de demonstração, com até 50 usuários virtuais, acompanhado ao vivo no Grafana.'
          : 'Para a carga, o k6 simula usuários que navegam pelo catálogo, consultam a biblioteca, adquirem jogos, entram e se cadastram. Este painel do Grafana foi salvo ao fim de uma execução do perfil de demonstração, com até 50 usuários virtuais.'),
        ...(comDocker ? [fala('Código do k6, enquanto o teste sobe', 'Na tela está o roteiro do k6. A cada passo, ele sorteia uma ação: 60% de catálogo, 20% de biblioteca, 10% de aquisição, 7% de login e 3% de cadastro, com uma pausa de meio a um segundo e meio. Antes da carga, ele cria os dados do teste.')] : []),
        fala('Painel do Grafana', 'O painel mostra os pedidos por segundo, o tempo de resposta por rota, os status das respostas, o uso de processador e a memória. A resposta 409, de aquisição repetida, é esperada.'),
        // Dita com o gráfico subindo. Se o teste não cumprir as metas, a gravação para.
        ...(comDocker ? [fala('Painel do Grafana, com a carga perto do pico', 'Conforme os usuários virtuais aumentam, os pedidos por segundo sobem junto, e o tempo de resposta segue bem abaixo das metas.')] : []),
        fala('Resumo por perfil', 'Em todos os perfis, até o de estresse, com 300 usuários virtuais e mais de 80 mil pedidos, não houve falhas, aquisições duplicadas nem erros no servidor. Até 300 usuários, não chegamos ao ponto de degradação.'),
        fala('Resumo por perfil', 'Num teste de disputa, 20 pedidos simultâneos pelo mesmo jogo resultam em exatamente uma aquisição. Os números vêm de uma única máquina e servem para comparar versões.'),
        fala('Consulta da biblioteca', 'Na consulta da biblioteca, a nova versão com um único join no Entity Framework rendeu cerca de 39% mais que a anterior. O Dapper rendeu cerca de 27% mais que ela.'),
      ],
      async executar(ctx) {
        const mostrarResultados = async () => {
          await ctx.mostrar(P.tabela('Resultado por perfil', 'k6, API em Release e SQL Server na mesma máquina',
            COLUNAS_DA_CARGA, rodadaDaEntrega(materiais.carga), { fonte: 30 },
            'Metas de p95: leitura abaixo de 300 ms e aquisição abaixo de 500 ms. A tabela traz a rodada com o código da entrega; as anteriores estão em docs/fase-1/evidencias/carga.md.'));
          // Ao vivo há duas falas a mais antes destas.
          const primeira = comDocker ? 4 : 2;
          await ctx.narrar(primeira);
          await ctx.narrar(primeira + 1);
          await ctx.mostrar(P.tabela('Consulta da biblioteca', '20 usuários virtuais sem pausa, bibliotecas de 50 jogos',
            ['Versão da consulta', ...materiais.consulta.cabecalho.slice(1)], versoesDaConsulta(materiais.consulta),
            { fonte: 29 }, '"Antes" é a consulta anterior; as outras duas versões foram medidas duas vezes cada.'));
          await ctx.narrar(primeira + 2);
        };
        if (comDocker) {
          await ctx.cargaAoVivo({
            enquantoSobe: async () => {
              await ctx.narrar(0);
              await ctx.narrar(1);
            },
            noPainel: () => ctx.narrar(2),
            noPico: () => ctx.narrar(3),
            enquantoTermina: mostrarResultados,
          });
        } else {
          await ctx.mostrar(P.quadro('Teste de carga no Grafana', 'Perfil de demonstração, execução anterior',
            path.join(RAIZ, 'docs', 'fase-1', 'evidencias', 'painel-demonstracao-grafana.png')));
          await P.focar(ctx.page, undefined, true);
          await ctx.narrar(0);
          await ctx.narrar(1, () => P.focar(ctx.page, { x: 0, y: 0, l: 1, a: 0.66 }));
          await mostrarResultados();
        }
      },
    },
    {
      id: 'opcionais',
      titulo: 'Opcionais: GraphQL, Dapper, MongoDB e Domain Storytelling',
      falas: [
        fala('GraphQL na tela Nitro', 'Passando aos opcionais: com o GraphQL, quem consulta escolhe os filtros e os campos. Ele usa o mesmo login e as mesmas regras da API REST, e permite somente consultas. Sem o token, a tela nem consegue ler o esquema, como indica o aviso em vermelho. Com ele, a consulta funciona.'),
        fala('Dapper', 'O Dapper é uma segunda versão da consulta da biblioteca, escolhida por configuração. Um teste com SQL Server exige o mesmo resultado das duas. O padrão continua o Entity Framework.'),
        fala('Estrutura do MongoDB', 'O MongoDB guarda uma cópia dos eventos de domínio, um documento por evento, sem dados pessoais. O índice por agregado permite ver o histórico de cada um.'),
        fala('Documentos no MongoDB', 'A gravação é feita em segundo plano: se o MongoDB cair, a API continua funcionando. O SQL Server segue como a fonte dos dados.'),
        fala('Domain Storytelling', 'Por último, o Domain Storytelling conta, em frases numeradas, como uma pessoa entra na plataforma e como um jogo chega à biblioteca.'),
      ],
      async executar(ctx) {
        await ctx.graphql(0);
        await ctx.mostrar(P.codigo('Dapper', 'Infrastructure/Persistence/ConsultasDaBiblioteca.cs',
          trecho('TheThroneOfGames.Infrastructure/Persistence/ConsultasDaBiblioteca.cs', 'public sealed class ConsultaDaBibliotecaDapper'),
          { fonte: 22, destaques: ['SELECT', 'INNER JOIN', 'WHERE', 'ORDER BY'] }));
        await ctx.narrar(1);
        const mongo = await ctx.documentosDoMongo();
        await ctx.mostrar(P.tabela('MongoDB: estrutura', 'Banco fcg, coleção eventos_de_dominio',
          ['Campo', 'Tipo', 'Conteúdo'], [
            ['_id', 'texto (GUID)', 'Identificador do evento'],
            ['eventType e eventVersion', 'texto e inteiro', 'Contrato do evento, como JogoAdquirido, versão 1'],
            ['aggregateName e aggregateId', 'texto', 'Agregado que gerou o evento'],
            ['occurredAt', 'data (UTC)', 'Quando aconteceu'],
            ['correlationId', 'texto', 'Requisição de origem, o mesmo ID do log'],
            ['payload', 'documento', 'Dados do evento, sem dados pessoais'],
          ], { fonte: 28 }, `Índices: _id, { aggregateId: 1, occurredAt: 1 } e { eventType: 1 }.`));
        await ctx.narrar(2);
        await ctx.mostrar(P.duasColunas('MongoDB: documentos', mongo.origem,
          { titulo: 'JogoAdquirido', fonte: 21, texto: mongo.adquirido, quebrar: true },
          { titulo: mongo.outroTitulo, fonte: 21, texto: mongo.outro, quebrar: true }));
        await ctx.narrar(3);
        await quadro(ctx, 'Domain Storytelling', 'Um jogo chega à biblioteca', '10-ds-do-jogo-a-biblioteca');
        await ctx.narrar(4);
      },
    },
    {
      id: 'encerramento',
      titulo: 'Encerramento',
      falas: [
        fala('Capa final', 'Com isso, mostramos os requisitos obrigatórios e os quatro opcionais. O código, a documentação de domínio e as instruções para rodar estão no repositório. Obrigado.'),
      ],
      async executar(ctx) {
        await ctx.mostrar(P.capa('Obrigado', 'FIAP Cloud Games, Fase 1', [
          `Código: ${linkDoCodigo}`, 'Documentação de domínio: docs/fase-1/ddd', 'Como rodar: README.md',
        ]));
        await ctx.narrar(0);
      },
    },
  ];
}

/** O roteiro em Markdown, para conferir o texto ou narrar com voz humana. */
function roteiroEmMarkdown(cenas, falasGravadas = []) {
  const tempo = (s) => `${String(Math.floor(s / 60)).padStart(2, '0')}:${String(Math.floor(s % 60)).padStart(2, '0')}`;
  const linhas = [
    '# Roteiro do vídeo: FIAP Cloud Games, Fase 1',
    '',
    'Gerado de `tools/fase1/video/roteiro.js`. Cada fala toca enquanto a tela mostra o que está ao lado.',
    'Para narrar com voz humana, leia as falas no mesmo ritmo e grave sobre o vídeo sem áudio.',
    'Para gravar tudo à mão, com os passos de cada cena e as falas ajustadas para quem fala ao vivo, siga o',
    '[guia de gravação manual](GUIA-DE-GRAVACAO-MANUAL.md).',
  ];
  for (const cena of cenas) {
    const primeira = falasGravadas.find((f) => f.cena === cena.id);
    linhas.push('', `## ${cena.titulo}${primeira ? ` (a partir de ${tempo(primeira.inicio)})` : ''}`, '',
      '| Na tela | Fala |', '|---|---|',
      ...cena.falas.map((f) => `| ${f.mostra} | ${f.texto} |`));
  }
  return `${linhas.join('\n')}\n`;
}

module.exports = { montarRoteiro, roteiroEmMarkdown };
