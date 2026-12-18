# FIAP Cloud Games: Tech Challenge, Fase 1

API REST de **cadastro de usuários e biblioteca de jogos adquiridos**, a base da plataforma FIAP
Cloud Games (FCG). É um monólito em camadas, modelado com DDD.

> **Sobre a versão do .NET:** o enunciado cita .NET 8, que saiu de suporte em 10/11/2026. A entrega
> usa **.NET 10**, a versão com suporte de longo prazo ([ADR-0006](docs/ai/knowledge/decisions/ADR-0006-Fase1-monolito-net10.md)).

## Objetivos

- Cadastrar e autenticar usuários, com dois níveis de acesso.
- Permitir que o usuário adquira jogos e consulte a própria biblioteca.
- Permitir que o administrador cadastre jogos, administre usuários e crie promoções.
- Servir de base para as próximas fases, com testes, documentação de domínio e logs estruturados.

## Requisitos e onde estão

| Requisito | Como foi atendido |
|---|---|
| Cadastro com nome, e-mail e senha | `POST /api/usuario/pre-register`; e-mail válido e único; senha com 8 ou mais caracteres, letra, número e caractere especial |
| JWT e dois perfis | Perfis `User` e `Admin`; o cadastro público sempre cria `User` |
| Usuário: plataforma e biblioteca | Catálogo com preço vigente, aquisição e biblioteca |
| Admin: jogos, usuários e promoções | Rotas em `/api/admin/*` |
| Monólito | Uma API e um banco SQL Server |
| EF Core com migrations | `TheThroneOfGames.Infrastructure`: mapeamento em `Persistence/` e 7 migrations em `Migrations/`, aplicadas ao subir |
| Controllers, erros e logs | Controllers MVC; erros em `problem+json`; logs JSON com correlation id |
| Swagger | `/swagger`, com exemplos preenchidos |
| Testes das regras de negócio | 273 testes ([Testes](#testes)) |
| TDD ou BDD | Os dois ([Testes](#testes)) |
| DDD e Event Storming | [Documento de domínio](docs/fase-1/ddd/README.md) |
| Opcionais | Dapper, GraphQL, MongoDB e Domain Storytelling ([Opcionais](#opcionais)) |

## Arquitetura

![Camadas do monólito](docs/fase-1/ddd/diagramas/11-camadas.png)

`API → Infrastructure → Application → Domain`. Domain e Application não usam pacotes NuGet, e os
testes de arquitetura quebram o build se uma camada de dentro enxergar uma de fora.

## Como rodar

### Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download) (versão em `global.json`).
- SQL Server: Express, Developer ou LocalDB.
- PowerShell 7 ou Windows PowerShell 5.1, para os comandos abaixo.

### Com .NET e SQL Server

Nenhum segredo fica no repositório. Em desenvolvimento, eles vêm do `user-secrets`, guardado fora
do projeto. Configure uma vez:

```powershell
$bytes = New-Object byte[] 48; [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($bytes)) --project TheThroneOfGames.API
```

Aponte para um **banco novo**. A API cria o banco e aplica as migrations ao subir, por isso não use
um banco com dados que você não quer alterar. Ajuste o nome da instância:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost\SQLEXPRESS;Initial Catalog=FiapCloudGames;Integrated Security=True;TrustServerCertificate=True;Encrypt=False" --project TheThroneOfGames.API
```

O primeiro administrador é criado quando e-mail e senha são informados. O e-mail precisa ser válido
(com um ponto depois do `@`), e a senha segue a mesma regra do cadastro, com letra, número e símbolo.
Valores inválidos impedem a API de subir:

```powershell
dotnet user-secrets set "Seed:Admin:Email" "<e-mail do admin>" --project TheThroneOfGames.API
```

```powershell
dotnet user-secrets set "Seed:Admin:Password" "<senha do admin>" --project TheThroneOfGames.API
```

Suba a API e abra <http://localhost:5184/swagger>:

```powershell
dotnet run --project TheThroneOfGames.API --launch-profile http
```

Sem a chave JWT (32 ou mais caracteres), a API não sobe.

### Com Docker Compose

Copie `.env.example` para `.env`, preencha os valores e suba. O ambiente tem SQL Server, API,
MongoDB, Prometheus e Grafana. A API fica em <http://localhost:5000/swagger>.

```powershell
docker compose up --build
```

> Este caminho **não foi verificado** nesta entrega. As configurações foram validadas, mas o
> ambiente completo não foi montado.

## Primeiro acesso pelo Swagger

1. `POST /api/usuario/pre-register`: o exemplo já vem preenchido. Copie o `activationToken`.
2. `POST /api/usuario/activate`: cole o token.
3. `POST /api/usuario/login`: copie o `token` (JWT).
4. Botão **Authorize**: cole só o token. O prefixo `Bearer` é acrescentado sozinho.

Para as rotas de administrador, faça o login com o administrador configurado e troque o token no
**Authorize**. O administrador não adquire jogos: para isso, use uma conta de perfil `User`.

## Rotas principais

| Área | Rotas |
|---|---|
| Conta | `POST /api/usuario/pre-register`, `/activate`, `/login`; `PUT /api/usuario/profile` |
| Catálogo | `GET /api/game?search=&genre=&supplier=&page=&pageSize=` (até 100 por página) |
| Biblioteca | `GET /api/library`, `GET /api/library/available`, `POST /api/library/{gameId}` |
| Admin: jogos | `/api/admin/game` (listar, consultar, cadastrar, alterar, excluir e `/{id}/enable`) |
| Admin: promoções | `/api/admin/promotion` (listar, consultar, criar, alterar e encerrar) |
| Admin: usuários | `/api/admin/user-management` (listar, consultar, cadastrar, alterar, excluir, `/role`, `/disable`, `/enable`) |
| Operação | `GET /metrics` (Prometheus), `GET /api/usuario/public-info` |

Excluir um jogo ou um usuário não apaga dados: o jogo sai do catálogo, e a conta é desativada. Os
erros vêm em `application/problem+json`, com `correlationId`, `traceId` e, nas recusas de negócio,
um `code`.

## Configuração

| Chave | Padrão | Para quê |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | instância local do autor | Banco SQL Server |
| `Jwt:Key` | nenhum | Assinatura do JWT (obrigatória) |
| `Seed:Admin:Name`, `:Email`, `:Password` | vazio | Primeiro administrador |
| `Activation:ExposeTokenInResponse` | `false` (`true` em desenvolvimento) | Devolve o token de ativação na resposta, porque não há envio de e-mail |
| `Swagger:Enabled` | `false` | Liga o Swagger fora do desenvolvimento |
| `Biblioteca:Consulta` | `EF` | `Dapper` troca a consulta da biblioteca |
| `GraphQL:Ide`, `GraphQL:EnderecoDaTela` | desligada | Tela `/graphql-ui` fora do desenvolvimento |
| `Mongo:ConnectionString`, `Mongo:Database` | desligado; `fcg` | Cópia dos eventos no MongoDB |

Em variáveis de ambiente, troque `:` por `__` (exemplo: `Jwt__Key`).

## Testes

| Projeto | Testes | O que cobre |
|---|---|---|
| `Domain.Tests` | 93 | Regras de negócio dos agregados e Value Objects, sem infraestrutura |
| `Application.Tests` | 38 | Casos de uso, com dublês |
| `Infrastructure.Tests` | 12 | Hash de senha, repositórios em memória e registro dos eventos no log |
| `Architecture.Tests` | 9 | Dependências entre camadas |
| `E2E.Tests` | 94 | A API por HTTP, com banco em memória: BDD, Swagger, GraphQL e segurança |
| `Integration.Tests` | 27 | SQL Server e MongoDB reais |

Os cinco primeiros não precisam de nenhum serviço:

```powershell
foreach ($p in 'Domain','Application','Infrastructure','Architecture','E2E') { dotnet test "TheThroneOfGames.$p.Tests" }
```

Para a solução inteira, informe um SQL Server. Os testes criam bancos temporários `fcg_it_*` e os
apagam no final:

```powershell
$env:INTEGRATION_DB_CONNECTION = "Server=localhost\SQLEXPRESS;Integrated Security=True;TrustServerCertificate=true;Encrypt=false"
```

Eles também usam um MongoDB, em `INTEGRATION_MONGO_CONNECTION` (padrão:
`mongodb://localhost:27017`). Um contêiner descartável, que responde só neste computador:

```powershell
docker run -d --rm --name fcg-mongo-teste -p 127.0.0.1:27017:27017 mongo:8.0
```

```powershell
dotnet test TheThroneOfGames.sln
```

**BDD:** o módulo Biblioteca tem
[17 cenários em português](TheThroneOfGames.E2E.Tests/Features/Biblioteca.feature) (23 casos),
executados com Reqnroll pela API.

**TDD:** nos Value Objects, na `PoliticaDePreco` e nas correções de falhas, o teste foi para o
histórico **antes** do código, em um commit marcado `(vermelho)`, seguido do commit `(verde)`:

```powershell
git log --oneline --reverse --grep="(vermelho)" --grep="(verde)" --fixed-strings
```

## Domain-Driven Design

O [documento de domínio](docs/fase-1/ddd/README.md) reúne:

- o **Event Storming** da [criação de usuários](docs/fase-1/ddd/diagramas/02-es-criacao-de-usuarios.png)
  e da [criação de jogos](docs/fase-1/ddd/diagramas/03-es-criacao-de-jogos.png), além da visão geral,
  da administração, das promoções e da aquisição;
- o mapa de contexto, os agregados e as camadas;
- o Domain Storytelling;
- a [linguagem ubíqua](docs/fase-1/ddd/linguagem-ubiqua.md) e as regras de negócio R1 a R18
  ([PRD](docs/ai/tasks/prd-fase1.json)).

## Opcionais

| Opcional | Como usar |
|---|---|
| **Dapper** | `Biblioteca:Consulta=Dapper` troca a consulta da biblioteca, que por padrão usa EF Core. [Comparação](docs/fase-1/evidencias/carga.md) |
| **GraphQL** | `POST /graphql`, somente leitura, com o mesmo JWT. Na tela `/graphql-ui`, informe o token em **Connection Settings → Authorization → Bearer** |
| **MongoDB** | `Mongo:ConnectionString` liga a cópia dos eventos de domínio. No `docker compose`, defina `MONGO_PASSWORD`. [Estrutura do banco](docs/fase-1/evidencias/mongodb.md) |
| **Domain Storytelling** | No [documento de domínio](docs/fase-1/ddd/README.md) |

Exemplo de consulta GraphQL, escolhendo filtros e campos:

```graphql
{ games(genre: "RPG", pageSize: 5) { totalItems items { name price currentPrice } } }
```

A tela do GraphQL (`ChilliCream.Nitro.App`) usa a ChilliCream License 1.0: o uso é gratuito, mas
não é código aberto.

## Simulação de uso e teste de carga

Precisam de Node, do `sqlcmd` e de um SQL Server com autenticação do Windows (ou `FCG_SQL_USER` e
`FCG_SQL_PASSWORD`). Cada execução sobe a API em Release num **banco novo**, com a chave JWT e a
senha do administrador geradas na hora, e apaga o banco ao terminar. Informe a instância em
`FCG_SQL_SERVER` (padrão: `localhost\SQLEXPRESS`). Prepare uma vez:

```powershell
cd tools; npm ci; npx playwright install chromium
```

Os 15 passos pelo Swagger UI, com a janela do navegador, a partir da pasta `tools`
([último resultado](docs/fase-1/evidencias/uso-swagger.md)):

```powershell
node fase1/uso-swagger.js --visivel
```

Carga com o [k6](https://k6.io) 2.4.0, no `PATH` ou em `K6_PATH`. Perfis: `smoke`, `carga`,
`estresse`, `pico`, `demonstracao`, `concorrencia` e `todos`
([resultados](docs/fase-1/evidencias/carga.md)):

```powershell
node fase1/carga.js smoke
```

Com o painel no Grafana. Precisa do Docker e das imagens `prom/prometheus:latest` e
`grafana/grafana:10.2.0`, que o comando não baixa. Para abrir o painel, defina antes
`GF_SECURITY_ADMIN_PASSWORD` e entre como `admin`:

```powershell
node fase1/carga.js demonstracao --manter-grafana
```

## Segurança e privacidade

- Chave JWT, senhas e connection strings ficam fora do repositório (`user-secrets` ou `.env`).
- Senhas guardadas com PBKDF2 e comparadas em tempo constante.
- O token de ativação vale uma única vez e só volta na resposta quando a configuração permite.
- Logs e eventos não levam nome, e-mail, senha ou token, inclusive nos erros do banco.
- As imagens do `Dockerfile` são fixadas por digest, e a API roda com um usuário sem privilégios.

## Limitações conhecidas

- Não há envio de e-mail nem pagamento nesta fase.
- Um JWT já emitido continua válido por até 2 horas, mesmo que a conta seja desativada ou o perfil
  de administrador seja retirado. É um risco aceito nesta fase (R12).
- O MongoDB é uma cópia de melhor esforço: eventos na fila se perdem se a API cair.
- Os números de carga vêm de uma única máquina e servem para comparar versões, não para estimar a
  capacidade em produção.
- O `docker compose` completo não foi verificado.

## Estrutura do repositório

| Pasta | Conteúdo |
|---|---|
| `TheThroneOfGames.API` | Controllers, GraphQL, Swagger, middlewares e composição |
| `TheThroneOfGames.Application` | Casos de uso e portas |
| `TheThroneOfGames.Domain` | Agregados, Value Objects, eventos e regras |
| `TheThroneOfGames.Infrastructure` | EF Core, Dapper, MongoDB e segurança |
| `TheThroneOfGames.*.Tests` | Os seis projetos de teste |
| `docs/fase-1` | [Plano e resultados](docs/fase-1/PLANO-FASE-1.md), domínio, evidências e [roteiro do vídeo](docs/fase-1/video/ROTEIRO.md) |
| `docs/ai` | PRD, decisões de arquitetura (ADRs) e contexto do projeto |
| `tools` | Diagramas, simulação de uso, carga, vídeo e relatório de entrega |
| `monitoring` | Prometheus e painéis do Grafana |
