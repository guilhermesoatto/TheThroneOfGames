# Roteiro do vídeo: FIAP Cloud Games, Fase 1

Gerado de `tools/fase1/video/roteiro.js`. Cada fala toca enquanto a tela mostra o que está ao lado.
Para narrar com voz humana, leia as falas no mesmo ritmo e grave sobre o vídeo sem áudio.
Para gravar tudo à mão, com os passos de cada cena e as falas ajustadas para quem fala ao vivo, siga o
[guia de gravação manual](GUIA-DE-GRAVACAO-MANUAL.md).

## Abertura (a partir de 00:00)

| Na tela | Fala |
|---|---|
| Capa | Este é o Tech Challenge da fase 1 da FIAP Cloud Games. A plataforma vai vender jogos digitais e gerir servidores de partidas. Nesta fase, fazemos a base: o cadastro de usuários e a biblioteca de jogos adquiridos. |
| Capa | A narração é de uma voz sintética. A entrega é um monólito em .NET 10 com SQL Server. O enunciado cita .NET 8, que saiu de suporte, por isso usamos a versão atual com suporte longo. |

## Domínio: Event Storming e linguagem ubíqua (a partir de 00:35)

| Na tela | Fala |
|---|---|
| Event Storming: visão geral | O domínio foi modelado com Event Storming. Nesta visão geral, os eventos aparecem em ordem de tempo, em três módulos: identidade e acesso, catálogo e biblioteca. |
| Criação de usuários, primeira parte | Este é o fluxo obrigatório de criação de usuários. O visitante faz o pré-cadastro, e o agregado Usuário aplica as regras: e-mail válido e único, senha forte e perfil sempre de usuário comum. |
| Criação de usuários, segunda parte | Depois vêm a ativação, com um token de uso único, e a autenticação. Os cadastros recusados aparecem como eventos alternativos. |
| Criação de jogos | O segundo fluxo obrigatório é a criação de jogos. Só o administrador cadastra. O nome é único, o preço não tem valor máximo, e um jogo excluído sai do catálogo, mas continua com quem já o adquiriu. |
| Mapa de contexto | No mapa de contexto, os módulos conversam dentro do mesmo processo. O catálogo informa à biblioteca a disponibilidade e o preço. E-mail e pagamento ficam para depois. |
| Linguagem ubíqua | Os quadros, o código e os testes usam a mesma linguagem. As 18 regras de negócio foram revisadas e aprovadas antes da implementação. |

## Arquitetura e código (a partir de 02:03)

| Na tela | Fala |
|---|---|
| Camadas | São quatro camadas, e as dependências apontam para dentro. O domínio não conhece banco nem web e não usa nenhum pacote externo. Testes de arquitetura impedem que isso mude. |
| Agregados | São quatro agregados: Usuário, Jogo, Promoção e Biblioteca. Um referencia o outro somente pelo identificador. |
| Código: pré-cadastro e senha | No código, o perfil do cadastro público é fixo, e a senha é um Value Object, que só existe quando cumpre a política. As recusas de negócio voltam como resultado, e não como exceção. |
| Código: preço vigente e aquisição | O preço vigente vem de um serviço de domínio. E a biblioteca recusa um jogo repetido, um jogo indisponível e a aquisição por um administrador. |

## Persistência com Entity Framework Core (a partir de 02:57)

| Na tela | Fala |
|---|---|
| Mapeamento e migrations | A persistência usa Entity Framework Core. O mapeamento fica em classes de configuração, com índice único para o e-mail e para o nome do jogo. As 7 migrations são aplicadas quando a API sobe. |
| Tabelas do banco desta gravação | Estas são as tabelas criadas no banco SQL Server desta gravação. |

## Uso pelo Swagger (a partir de 03:22)

| Na tela | Fala |
|---|---|
| Swagger UI | Agora o uso pelo Swagger. A API roda em Release, num banco novo. Um roteiro automatizado usa a tela como uma pessoa: Try it out, preencher e executar. |
| Passo 1: Cadastro com e-mail inválido | Primeiro, um cadastro com e-mail inválido. A API recusa. |
| Passo 2: Cadastro com senha fraca | Uma senha fraca também é recusada, e a mensagem diz o que falta. |
| Passo 3: Cadastro tentando enviar o perfil Admin | Alguém tenta se cadastrar como administrador. O campo é ignorado, e a conta nasce como usuário comum. |
| Passo 4: Cadastro válido | Um cadastro válido fica pendente. Sem envio de e-mail nesta fase, o token de ativação volta na resposta, só na demonstração. |
| Passo 5: Mesmo e-mail de novo, em maiúsculas | O mesmo e-mail, mesmo em letras maiúsculas, gera conflito. |
| Passo 6: Login antes de ativar | Antes de ativar a conta, o login é negado. |
| Passo 7: Ativar a conta e reutilizar o token | A conta é ativada, e o mesmo token não funciona de novo. |
| Passo 8: Login e Authorize | No login, a API devolve o JWT, que colocamos no botão Authorize. |
| Passo 9: Rota de administrador sem token e com perfil User | Uma rota de administrador responde 401 sem token, e 403 para um usuário comum. |
| Passo 10: Admin cadastra um jogo e tenta um preço negativo | O administrador cadastra um jogo. Um preço negativo é recusado. |
| Passo 11: Admin cria uma promoção por categoria | Depois, cria uma promoção de 20% para a categoria RPG. |
| Passo 12: Usuária vê o preço promocional, adquire e tenta de novo | A usuária vê o preço com desconto e adquire o jogo. A segunda tentativa é recusada. |
| Passo 13: Usuária consulta a biblioteca | Na biblioteca aparece o jogo, com o preço que foi pago. |
| Passo 14: Admin desativa a usuária, que tenta entrar e se reativar | O administrador desativa a conta. A usuária não entra mais, e o token antigo não a reativa. |
| Passo 15: Localizar no log o correlation id de uma resposta de erro | Toda resposta de erro traz um correlation id. É com ele que achamos a requisição no log, como veremos a seguir. |

## Erros e logs (a partir de 05:40)

| Na tela | Fala |
|---|---|
| Resposta de erro e linha do log | Todos os erros seguem o formato problem+json, com o código da regra, um correlation id e um trace id. No log estruturado, a mesma requisição aparece com o status e o identificador de quem pediu. |
| Resposta de erro e linha do log | Falhas inesperadas passam por um único middleware, que não mostra detalhes internos ao cliente. E o log não leva nome, e-mail, senha nem token. |

## Testes, BDD e TDD (a partir de 06:08)

| Na tela | Fala |
|---|---|
| Resultado dos testes | Esta é a saída dos testes, executados antes da gravação: 273 aprovados. Eles cobrem o domínio, os casos de uso, a arquitetura, a API por HTTP e o banco de dados real. |
| Cobertura por camada | A cobertura de linhas passa de 96% no domínio e nos casos de uso, e de 98% na API. |
| Cenários BDD | A biblioteca foi desenvolvida com BDD. Os cenários, em português, foram escritos antes do código e rodam pela própria API, com o Reqnroll. |
| Histórico de TDD | O TDD aparece no histórico do repositório: primeiro o commit com o teste vermelho, e depois o commit que o deixa verde. |

## Teste de carga (a partir de 06:59)

| Na tela | Fala |
|---|---|
| Código do k6, enquanto o teste sobe | Para a carga, o k6 simula usuários que navegam pelo catálogo, consultam a biblioteca, adquirem jogos, entram e se cadastram. Este é o perfil de demonstração, com até 50 usuários virtuais, acompanhado ao vivo no Grafana. |
| Código do k6, enquanto o teste sobe | Na tela está o roteiro do k6. A cada passo, ele sorteia uma ação: 60% de catálogo, 20% de biblioteca, 10% de aquisição, 7% de login e 3% de cadastro, com uma pausa de meio a um segundo e meio. Antes da carga, ele cria os dados do teste. |
| Painel do Grafana | O painel mostra os pedidos por segundo, o tempo de resposta por rota, os status das respostas, o uso de processador e a memória. A resposta 409, de aquisição repetida, é esperada. |
| Painel do Grafana, com a carga perto do pico | Conforme os usuários virtuais aumentam, os pedidos por segundo sobem junto, e o tempo de resposta segue bem abaixo das metas. |
| Resumo por perfil | Em todos os perfis, até o de estresse, com 300 usuários virtuais e mais de 80 mil pedidos, não houve falhas, aquisições duplicadas nem erros no servidor. Até 300 usuários, não chegamos ao ponto de degradação. |
| Resumo por perfil | Num teste de disputa, 20 pedidos simultâneos pelo mesmo jogo resultam em exatamente uma aquisição. Os números vêm de uma única máquina e servem para comparar versões. |
| Consulta da biblioteca | Na consulta da biblioteca, a nova versão com um único join no Entity Framework rendeu cerca de 39% mais que a anterior. O Dapper rendeu cerca de 27% mais que ela. |

## Opcionais: GraphQL, Dapper, MongoDB e Domain Storytelling (a partir de 09:22)

| Na tela | Fala |
|---|---|
| GraphQL na tela Nitro | Passando aos opcionais: com o GraphQL, quem consulta escolhe os filtros e os campos. Ele usa o mesmo login e as mesmas regras da API REST, e permite somente consultas. Sem o token, a tela nem consegue ler o esquema, como indica o aviso em vermelho. Com ele, a consulta funciona. |
| Dapper | O Dapper é uma segunda versão da consulta da biblioteca, escolhida por configuração. Um teste com SQL Server exige o mesmo resultado das duas. O padrão continua o Entity Framework. |
| Estrutura do MongoDB | O MongoDB guarda uma cópia dos eventos de domínio, um documento por evento, sem dados pessoais. O índice por agregado permite ver o histórico de cada um. |
| Documentos no MongoDB | A gravação é feita em segundo plano: se o MongoDB cair, a API continua funcionando. O SQL Server segue como a fonte dos dados. |
| Domain Storytelling | Por último, o Domain Storytelling conta, em frases numeradas, como uma pessoa entra na plataforma e como um jogo chega à biblioteca. |

## Encerramento (a partir de 10:44)

| Na tela | Fala |
|---|---|
| Capa final | Com isso, mostramos os requisitos obrigatórios e os quatro opcionais. O código, a documentação de domínio e as instruções para rodar estão no repositório. Obrigado. |
