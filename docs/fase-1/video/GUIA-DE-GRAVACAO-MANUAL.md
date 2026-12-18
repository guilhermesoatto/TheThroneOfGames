# Guia de gravação manual do vídeo: FIAP Cloud Games, Fase 1

Use este guia para gravar o vídeo você mesmo, com a sua voz. Ele traz, para cada cena, **o que mostrar**,
**o que fazer** e **o que dizer**. As falas vêm do [roteiro automático](ROTEIRO.md), ajustadas para
quem fala ao vivo: sem a menção à voz sintética e sem as frases sobre "roteiro automatizado".

- **Limite do enunciado:** 15 minutos. O alvo abaixo é de **13:15**, o que deixa 1:45 de folga.
- **Rodar localmente basta**, segundo o enunciado. Não precisa publicar a aplicação.
- O vídeo automático de referência, com a mesma ordem de cenas, está em `docs/videos/FCG_FASE1.mp4`
  (fora do Git, só no seu computador).

## 1. Antes de gravar

### 1.1 Subir a API num banco só para o vídeo

Os comandos funcionam no **Windows PowerShell 5.1** e no PowerShell 7. Abra o PowerShell **na pasta em
que a branch `release/fase-1-monolito` está aberta**: é onde ficam `TheThroneOfGames.API` e o resto do
código. Se não souber qual é, rode `git worktree list` em qualquer pasta do repositório e procure a linha
com `[release/fase-1-monolito]`.

Os comandos usam **variáveis só desta janela**: elas somem ao fechá-la e não alteram os `user-secrets`
nem o seu banco de uso. Troque `localhost\SQLEXPRESS` pelo nome da **sua** instância do SQL Server (para
ver as que existem: `Get-Service 'MSSQL$*'`) e preencha a senha, **sem deixar sinais `<` e `>`**:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost\SQLEXPRESS;Initial Catalog=FiapCloudGames_Video;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$bytes = New-Object byte[] 48
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$env:Jwt__Key = [Convert]::ToBase64String($bytes)
$env:Seed__Admin__Email = "admin@fcg.local"
$env:Seed__Admin__Password = "<senha do administrador>"
$env:GraphQL__EnderecoDaTela = "http://localhost:5184/graphql"
```

Confira a chave: `$env:Jwt__Key.Length` deve mostrar **64**.

- O e-mail do administrador precisa ter um ponto depois do `@` (`admin@fcg.local` serve). `admin@admin`
  **não** passa.
- A senha do administrador deve ser **forte**: 8 ou mais caracteres, com letra, número **e símbolo**
  (por exemplo, uma palavra, um `@` e números). Use uma senha **só para este vídeo**: ela vai aparecer na
  tela, no corpo do login.
- Se o e-mail ou a senha não cumprirem essas regras, **a API não sobe** e mostra
  `Seed:Admin:Email inválido` ou `Seed:Admin:Password inválida`. Corrija a variável e suba de novo.
- O banco `FiapCloudGames_Video` é criado e recebe as 7 migrations quando a API sobe. Use um nome que
  ainda não exista.

Limpe a tela do terminal (`Clear-Host`) e suba a API:

```powershell
dotnet run --project TheThroneOfGames.API --launch-profile http
```

Quando aparecer `Now listening on: http://localhost:5184`, abra <http://localhost:5184/swagger>.
Deixe **esta janela do terminal visível e separada**: o log da API, em JSON, é usado na cena 6.

> **Se errar e quiser gravar de novo:** o cadastro e o jogo do exemplo já existiriam e dariam 409.
> Pare a API (`Ctrl+C`), troque o nome do banco na variável (por exemplo, `FiapCloudGames_Video2`) e suba
> de novo. Cada tentativa começa do zero.

### 1.2 Preparar a tela e o som

- Grave em 1920 x 1080 e deixe o **zoom do navegador em 125% a 150%** no Swagger e na tela do GraphQL.
- Feche notificações (modo **Não perturbe** do Windows), abas pessoais, favoritos e janelas de mensagens.
- Aumente a fonte do terminal e do editor. Um bom teste: ler o texto de longe, na tela cheia.
- Grave só a janela do navegador, do terminal e do editor, e não a tela inteira. No OBS Studio, use
  **Captura de janela**; na Barra de Jogos do Windows (`Win + G`), a gravação já é só da janela ativa.
- Teste o microfone: fale em ritmo calmo, sem encostar nas teclas durante a fala.
- Os trechos de código ficam melhores com a linha importante **destacada** (selecione a linha antes de falar).

### 1.3 Deixar tudo aberto, na ordem das cenas

| Onde | O que deixar aberto |
|---|---|
| Navegador, aba 1 | `http://localhost:5184/swagger` |
| Navegador, aba 2 | Os diagramas, abertos do disco ou do GitHub (veja a cena 2) |
| Navegador, aba 3 | `http://localhost:5184/graphql-ui/` (com a barra no final) |
| Editor (VS Code) | Os arquivos de código das cenas 3, 4, 7 e 9 |
| Terminal 1 | A API rodando (log em JSON) |
| Terminal 2 | O resultado dos testes, rodados **antes** (cena 7) |

Faça um **ensaio completo** antes de gravar. Ele também serve para medir o tempo.

## 2. Tempo de cada cena

| # | Cena | Alvo | Acumulado |
|---|---|---|---|
| 1 | Abertura | 0:40 | 0:40 |
| 2 | Event Storming e linguagem ubíqua | 1:50 | 2:30 |
| 3 | Arquitetura e código | 1:10 | 3:40 |
| 4 | Persistência com Entity Framework Core | 0:40 | 4:20 |
| 5 | Uso pelo Swagger | 4:15 | 8:35 |
| 6 | Erros e logs | 0:40 | 9:15 |
| 7 | Testes, BDD e TDD | 1:10 | 10:25 |
| 8 | Teste de carga | 1:00 | 11:25 |
| 9 | Opcionais | 1:30 | 12:55 |
| 10 | Encerramento | 0:20 | 13:15 |

Se o ensaio passar de 14:00, corte primeiro os passos opcionais do Swagger (5 e 15) e fale menos nos diagramas.

## 3. As cenas

### Cena 1: Abertura (0:40)

**Mostre:** a página do repositório no GitHub (README no topo) ou uma capa simples com o título.

**Faça:** diga seu nome e o grupo antes da fala. O enunciado pede o nome do grupo e dos participantes
no relatório; no vídeo é só uma apresentação curta.

**Diga:**
> Olá, eu sou *<seu nome>*, *<nome do grupo ou "entrega individual">*. Este é o Tech Challenge da fase 1
> da FIAP Cloud Games. A plataforma vai vender jogos digitais e gerir servidores de partidas. Nesta fase,
> fazemos a base: o cadastro de usuários e a biblioteca de jogos adquiridos. A entrega é um monólito em
> .NET 10 com SQL Server. O enunciado cita .NET 8, que saiu de suporte em novembro de 2026, por isso
> usamos a versão atual com suporte longo.

### Cena 2: Event Storming e linguagem ubíqua (1:50)

**Mostre**, nesta ordem, as imagens de `docs/fase-1/ddd/diagramas/` (abra no navegador e use o zoom
para ler; o mesmo conteúdo está no [documento de domínio](../ddd/README.md)):

1. `01-es-big-picture.png`
2. `02-es-criacao-de-usuarios.png` (dê zoom na metade esquerda e depois na direita)
3. `03-es-criacao-de-jogos.png`
4. `07-mapa-de-contexto.png`
5. `docs/fase-1/ddd/linguagem-ubiqua.md`

**Diga:**
> **(visão geral)** O domínio foi modelado com Event Storming. Nesta visão geral, os eventos aparecem em
> ordem de tempo, em três módulos: identidade e acesso, catálogo e biblioteca.
>
> **(criação de usuários, parte 1)** Este é o fluxo obrigatório de criação de usuários. O visitante faz o
> pré-cadastro, e o agregado Usuário aplica as regras: e-mail válido e único, senha forte e perfil sempre
> de usuário comum.
>
> **(parte 2)** Depois vêm a ativação, com um token de uso único, e a autenticação. Os cadastros
> recusados aparecem como eventos alternativos.
>
> **(criação de jogos)** O segundo fluxo obrigatório é a criação de jogos. Só o administrador cadastra. O
> nome é único, o preço não tem valor máximo, e um jogo excluído sai do catálogo, mas continua com quem
> já o adquiriu.
>
> **(mapa de contexto)** No mapa de contexto, os módulos conversam dentro do mesmo processo. O catálogo
> informa à biblioteca a disponibilidade e o preço. E-mail e pagamento ficam para depois.
>
> **(linguagem ubíqua)** Os quadros, o código e os testes usam a mesma linguagem. As 18 regras de
> negócio foram revisadas e aprovadas antes da implementação.

### Cena 3: Arquitetura e código (1:10)

**Mostre:**

1. `docs/fase-1/ddd/diagramas/11-camadas.png`
2. `docs/fase-1/ddd/diagramas/08-agregados.png` (zoom na parte de cima)
3. No editor, o método `PreCadastrar` de `TheThroneOfGames.Domain/Identidade/Usuario.cs` e o método
   `Criar` de `TheThroneOfGames.Domain/Identidade/Senha.cs`
4. No editor, `CalcularPrecoVigente` de `TheThroneOfGames.Domain/Catalogo/PoliticaDePreco.cs` e
   `Adquirir` de `TheThroneOfGames.Domain/Bibliotecas/Biblioteca.cs`

**Faça:** destaque, ao falar, a linha com `PerfilDeAcesso.Usuario` (em `PreCadastrar`), as linhas
`faltando.Add` (em `Criar`) e as três linhas de `return` do início de `Adquirir`.

**Diga:**
> **(camadas)** São quatro camadas, e as dependências apontam para dentro. O domínio não conhece banco nem
> web e não usa nenhum pacote externo. Testes de arquitetura impedem que isso mude.
>
> **(agregados)** São quatro agregados: Usuário, Jogo, Promoção e Biblioteca. Um referencia o outro somente
> pelo identificador.
>
> **(código, usuário e senha)** No código, o perfil do cadastro público é fixo, e a senha é um Value
> Object, que só existe quando cumpre a política. As recusas de negócio voltam como resultado, e não como
> exceção.
>
> **(código, preço e biblioteca)** O preço vigente vem de um serviço de domínio. E a biblioteca recusa um
> jogo repetido, um jogo indisponível e a aquisição por um administrador.

### Cena 4: Persistência com Entity Framework Core (0:40)

**Mostre:**

1. No editor, a classe `UsuarioConfiguration` em
   `TheThroneOfGames.Infrastructure/Persistence/Configuracoes.cs`, com a linha `HasIndex(u => u.Email).IsUnique()`
2. A pasta `TheThroneOfGames.Infrastructure/Migrations` (7 migrations)
3. As tabelas do banco desta gravação. Em outro terminal:

```powershell
sqlcmd -S "<instância do SQL Server>" -E -C -d FiapCloudGames_Video -Q "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES ORDER BY TABLE_NAME"
```

Aparecem `__EFMigrationsHistory`, `ItensDaBiblioteca`, `Jogos`, `Promocoes` e `Usuarios`.

**Diga:**
> A persistência usa Entity Framework Core. O mapeamento fica em classes de configuração, com índice único
> para o e-mail e para o nome do jogo. As 7 migrations são aplicadas quando a API sobe. Estas são as
> tabelas criadas no banco SQL Server pelas migrations.

### Cena 5: Uso pelo Swagger (4:15)

**Mostre:** `http://localhost:5184/swagger`, com zoom. Em cada passo: **Try it out**, ajuste o corpo,
**Execute** e deixe a resposta na tela por um instante.

**Dicas:**
- Os exemplos de cadastro e de login do Swagger **já vêm preenchidos** com a mesma conta (`ana@fcg.local`).
  Na maioria dos passos, basta clicar em Execute.
- Para o botão **Authorize**, cole **só o token** (sem a palavra `Bearer`).
- Copie os tokens e os ids com `Ctrl+C` e cole onde precisar; não precisa mostrar o valor inteiro.
- Os passos **5** e **15** são opcionais: pule-os se o tempo apertar.

**Diga, antes do passo 1:**
> Agora, o uso pelo Swagger. A API está rodando num banco novo, só para esta gravação. Vou usar a tela
> como um usuário: Try it out, preencher e executar.

| # | O que fazer no Swagger | Resultado esperado | Diga |
|---|---|---|---|
| 1 | `POST /api/usuario/pre-register`. Troque o e-mail por `ana-sem-arroba`. | **400**, "E-mail inválido." | Primeiro, um cadastro com e-mail inválido. A API recusa. |
| 2 | Mesma rota. Volte o e-mail para `ana@fcg.local` e troque a senha por `12345678`. | **400**, "A senha precisa de uma letra e um caractere especial." | Uma senha fraca também é recusada, e a mensagem diz o que falta. |
| 3 | Mesma rota, com **outro e-mail** (por exemplo, `caio@fcg.local`), a senha do exemplo e a linha `"role": "Admin"` acrescentada ao JSON. Copie o `activationToken`. Em `POST /api/usuario/activate`, cole o token. Em `POST /api/usuario/login`, entre com o e-mail do Caio. | O login mostra `"role": "User"`. | Alguém tenta se cadastrar como administrador. O campo é ignorado, e a conta nasce como usuário comum. |
| 4 | Mesma rota de cadastro, com o exemplo **sem alterar** (`ana@fcg.local`). Copie o `activationToken`. | **200**, com `activationToken` | Um cadastro válido fica pendente. Sem envio de e-mail nesta fase, o token de ativação volta na resposta, só na demonstração. |
| 5 | *(opcional)* Mesmo cadastro, com o e-mail em **maiúsculas** (`ANA@FCG.LOCAL`). | **409**, "E-mail já cadastrado." | O mesmo e-mail, mesmo em letras maiúsculas, gera conflito. |
| 6 | `POST /api/usuario/login` com o exemplo (a Ana ainda não ativou). | **401**, "Credenciais inválidas ou conta não ativada." | Antes de ativar a conta, o login é negado. |
| 7 | `POST /api/usuario/activate`: cole o token em `activationToken` e execute. Execute **de novo**. | **200** e depois **400**, "Token inválido ou expirado." | A conta é ativada, e o mesmo token não funciona de novo. |
| 8 | Login da Ana. Copie o `token`. Botão **Authorize**: cole o token, **Authorize**, **Close**. | **200**, com `token` e perfil `User` | No login, a API devolve o JWT, que colocamos no botão Authorize. |
| 9 | `GET /api/admin/game`. Primeiro, **Authorize → Logout** e execute. Depois, **Authorize** de novo com o token da Ana e execute. | **401** e depois **403** | Uma rota de administrador responde 401 sem token, e 403 para um usuário comum. |
| 10 | Login do **administrador** (e-mail e senha que você configurou). **Authorize** com o token dele. `POST /api/admin/game` com o exemplo (Crônicas do Trono, RPG, 199,90): copie o `id` da resposta. Repita com outro nome e `"price": -10`. | **201** e depois **400**, "O preço não pode ser negativo." | O administrador cadastra um jogo. Um preço negativo é recusado. |
| 11 | `POST /api/admin/promotion` com o exemplo, que já vem **vigente** (20%, categoria RPG, de hoje a 7 dias). | **201**, `isActive: true` | Depois, cria uma promoção de 20% para a categoria RPG. |
| 12 | **Authorize** com o token da **Ana**. `GET /api/game`, com `search` = `Crônicas`: mostre `currentPrice` **159,92** e `discountPercent` **20**. `POST /api/library/{gameId}` com o `id` do jogo, **duas vezes**. | **201** (`pricePaid` 159,92) e depois **409** (`biblioteca.jogo_ja_adquirido`) | A usuária vê o preço com desconto e adquire o jogo. A segunda tentativa é recusada. **Copie o `correlationId` do 409.** |
| 13 | `GET /api/library` | **200**, com um jogo e preço pago 159,92 | Na biblioteca aparece o jogo, com o preço que foi pago. |
| 14 | **Authorize** com o token do administrador. `GET /api/admin/user-management`: ache o `id` da Ana. `POST /api/admin/user-management/{id}/disable`. Depois, **Authorize → Logout**, login da Ana e `activate` com o token antigo. | **200**, depois **401** no login e **400** na reativação | O administrador desativa a conta. A usuária não entra mais, e o token antigo não a reativa. |
| 15 | *(opcional)* Sem ação no Swagger: vá para a cena 6. | | Toda resposta de erro traz um correlation id. É com ele que achamos a requisição no log, como veremos a seguir. |

### Cena 6: Erros e logs (0:40)

**Mostre:**

1. No Swagger, a resposta **409** do passo 12: o corpo `application/problem+json` com `code`,
   `correlationId` e `traceId`.
2. No terminal da API, procure pelo `correlationId` que você copiou. No Windows Terminal, use
   `Ctrl + Shift + F`; no terminal do VS Code, `Ctrl + F`. A linha de log em JSON mostra o
   `StatusCode` 409, o `CorrelationId`, o `TraceId` e o `UserId`.

**Diga:**
> Todos os erros seguem o formato problem+json, com o código da regra, um correlation id e um trace id. No
> log estruturado, a mesma requisição aparece com o status e o identificador de quem pediu. Falhas
> inesperadas passam por um único middleware, que não mostra detalhes internos ao cliente. E o log não
> leva nome, e-mail, senha nem token.

### Cena 7: Testes, BDD e TDD (1:10)

**Antes de gravar**, rode os testes e deixe o resultado visível num terminal. O de integração precisa de
um SQL Server; ele cria bancos `fcg_it_*` e os apaga no final:

```powershell
$env:INTEGRATION_DB_CONNECTION = "Server=<instância do SQL Server>;Integrated Security=True;TrustServerCertificate=true;Encrypt=false"
foreach ($p in 'Domain','Application','Infrastructure','Architecture','E2E') { dotnet test "TheThroneOfGames.$p.Tests" }
dotnet test TheThroneOfGames.Integration.Tests --filter "FullyQualifiedName!~RegistroDeEventosMongo"
```

Isso dá **270 testes**. Os 3 que faltam usam um MongoDB e passam quando ele está disponível (nesse caso, rode
`dotnet test TheThroneOfGames.sln` e diga 273).

**Mostre:**

1. O terminal com os resultados dos testes.
2. A tabela de cobertura: no [plano](../PLANO-FASE-1.md), em *Resultado da Fase D*, a linha *Testes*
   (Domain 96%, Application 96,2%, Infrastructure 95,2% e API 98%, com o MongoDB). Sem os 3 testes do
   MongoDB, os números de Infrastructure e API são menores.
3. `TheThroneOfGames.E2E.Tests/Features/Biblioteca.feature` (cenários em português).
4. O histórico de TDD, no terminal:

```powershell
git log --oneline --reverse --grep="(vermelho)" --grep="(verde)" --fixed-strings
```

**Diga:**
> Esta é a saída dos testes, que executei antes da gravação: *270 aprovados* (ou 273, se rodou o MongoDB).
> Eles cobrem o domínio, os casos de uso, a arquitetura, a API por HTTP e o banco de dados real. A
> cobertura de linhas passa de 96% no domínio e nos casos de uso, e de 92% na API *(use o número do seu
> resultado; com o MongoDB, é 98%)*. A biblioteca foi desenvolvida com BDD: os cenários, em português,
> foram escritos antes do código e rodam pela própria API, com o Reqnroll. O TDD aparece no histórico do
> repositório: primeiro o commit com o teste vermelho, e depois o commit que o deixa verde.

### Cena 8: Teste de carga (1:00)

**Opção recomendada, sem Docker:** mostre os resultados e as imagens que já estão no repositório.

1. `docs/fase-1/evidencias/carga.md`, a tabela *Resumo por perfil*, nas linhas **(entrega)**
2. `docs/fase-1/evidencias/painel-demonstracao-entrega.png` (painel do Grafana da demonstração)
3. `docs/fase-1/evidencias/painel-estresse-entrega.png` (painel do estresse, com 300 usuários)
4. A seção *Consulta da biblioteca* do mesmo `carga.md`

**Diga:**
> Para a carga, o k6 simula usuários que navegam pelo catálogo, consultam a biblioteca, adquirem jogos,
> entram e se cadastram. Este painel do Grafana foi salvo ao fim de uma execução do perfil de
> demonstração, com até 50 usuários virtuais. Ele mostra os pedidos por segundo, o tempo de resposta por
> rota, os status das respostas, o uso de processador e a memória. A resposta 409, de aquisição repetida,
> é esperada. Em todos os perfis, até o de estresse, com 300 usuários virtuais e mais de 80 mil pedidos,
> não houve falhas, aquisições duplicadas nem erros no servidor. Até 300 usuários, não chegamos ao ponto de
> degradação. Num teste de disputa, 20 pedidos simultâneos pelo mesmo jogo resultam em exatamente uma
> aquisição. Os números vêm de uma única máquina e servem para comparar versões. Na consulta da
> biblioteca, a nova versão com um único join no Entity Framework rendeu cerca de 39% mais que a anterior.
> O Dapper rendeu cerca de 27% mais que ela.

**Opção ao vivo (precisa do Docker e leva uns 2 minutos a mais):** o perfil de demonstração dura 95
segundos. Só use se o Docker abrir sem problemas. As imagens `prom/prometheus:latest` e
`grafana/grafana:10.2.0` já precisam estar no computador (o comando não baixa nada):

```powershell
cd tools
npm ci
$env:FCG_SQL_SERVER = "<instância do SQL Server>"
$env:K6_PATH = "<caminho do k6.exe>"   # só se o k6 não estiver no PATH
$env:GF_SECURITY_ADMIN_PASSWORD = "<uma senha só para o Grafana>"
node fase1/carga.js demonstracao --manter-grafana
```

Quando o comando avisar `k6 em execução`, abra <http://127.0.0.1:3000>, entre como `admin` e abra
`/d/fcg-carga`. Ao terminar, desligue os contêineres com
`docker compose -f docker-compose.carga.yml down` (mantendo a variável `GF_SECURITY_ADMIN_PASSWORD`).

> **Cuidado com o Docker:** se ele mostrar uma tela de erro ao abrir, **não clique em "Reset to factory
> defaults"**: isso apaga as imagens. Use **Quit** e grave pela opção recomendada.

### Cena 9: Opcionais: GraphQL, Dapper, MongoDB e Domain Storytelling (1:30)

**GraphQL.** Aba 3, `http://localhost:5184/graphql-ui/`:

1. Clique em **Create Document**. O aviso vermelho *Schema fetch failed* aparece: sem token, a tela não
   lê o esquema. Fale a frase sobre isso agora.
2. Faça um login no Swagger (qualquer conta) e copie o `token`.
3. Clique no endereço no canto superior direito (**Connection Settings**), aba **Authorization**,
   **Type: Bearer**, cole o token e **Apply**.
4. Clique no ícone de recarregar o esquema, ao lado do endereço (`Ctrl + Alt + R`). O aviso some, e o
   rodapé mostra *Schema available*.
5. Digite ou cole a consulta, clique no ícone **Format Document** e depois em **Run**:

```graphql
{ games(genre: "RPG", pageSize: 3) { totalItems items { name price currentPrice } } }
```

**Dapper.** No editor, `ConsultaDaBibliotecaDapper` em
`TheThroneOfGames.Infrastructure/Persistence/ConsultasDaBiblioteca.cs`. Destaque o SQL.

**MongoDB.** Mostre `docs/fase-1/evidencias/mongodb.md`: a estrutura da coleção `eventos_de_dominio`
(campos e índices) e os dois documentos de exemplo. Eles são **de uma execução anterior**; diga isso. Para
mostrar ao vivo, com Docker: suba `docker run -d --rm --name fcg-mongo-teste -p 127.0.0.1:27017:27017 mongo:8.0`,
defina `$env:Mongo__ConnectionString = "mongodb://localhost:27017"` **antes** de subir a API, repita um
trecho do Swagger e consulte com
`docker exec fcg-mongo-teste mongosh --quiet fcg --eval "db.eventos_de_dominio.findOne({eventType:'JogoAdquirido'})"`.

**Domain Storytelling.** `docs/fase-1/ddd/diagramas/10-ds-do-jogo-a-biblioteca.png`.

**Diga:**
> **(GraphQL)** Passando aos opcionais: com o GraphQL, quem consulta escolhe os filtros e os campos. Ele
> usa o mesmo login e as mesmas regras da API REST, e permite somente consultas. Sem o token, a tela nem
> consegue ler o esquema, como indica o aviso em vermelho. Com ele, a consulta funciona.
>
> **(Dapper)** O Dapper é uma segunda versão da consulta da biblioteca, escolhida por configuração. Um
> teste com SQL Server exige o mesmo resultado das duas. O padrão continua o Entity Framework.
>
> **(MongoDB, estrutura)** O MongoDB guarda uma cópia dos eventos de domínio, um documento por evento, sem
> dados pessoais. O índice por agregado permite ver o histórico de cada um.
>
> **(MongoDB, documentos)** A gravação é feita em segundo plano: se o MongoDB cair, a API continua
> funcionando. O SQL Server segue como a fonte dos dados.
>
> **(Domain Storytelling)** Por último, o Domain Storytelling conta, em frases numeradas, como uma pessoa
> entra na plataforma e como um jogo chega à biblioteca.

### Cena 10: Encerramento (0:20)

**Mostre:** o README do repositório no GitHub, ou uma capa final com o link do repositório.

**Diga:**
> Com isso, mostramos os requisitos obrigatórios e os quatro opcionais. O código, a documentação de domínio
> e as instruções para rodar estão no repositório. Obrigado.

## 4. Conferir os requisitos do enunciado

| O enunciado pede | Onde aparece |
|---|---|
| Cadastro com nome, e-mail e senha, validação de e-mail e senha forte | Cena 5, passos 1 a 4 |
| JWT e dois perfis (Usuário e Admin) | Cena 5, passos 8 a 10 |
| Admin cadastra jogos, administra usuários e cria promoções | Cena 5, passos 10, 11 e 14 |
| Entity Framework Core com migrations | Cena 4 |
| Middleware de erros e logs estruturados | Cena 6 |
| Swagger | Cena 5 |
| Testes unitários e TDD ou BDD | Cena 7 |
| Event Storming (usuários e jogos) e princípios de DDD | Cenas 2 e 3 |
| Opcionais; estrutura do MongoDB | Cena 9 |

## 5. Depois de gravar

1. Veja o vídeo inteiro: a duração tem de ser **menor que 15:00**, o áudio tem de estar claro, e nenhuma
   senha sua nem dado pessoal pode aparecer.
2. Publique (por exemplo, no YouTube como não listado) e me envie o link: eu coloco no relatório de entrega
   e gero o PDF final.
3. Feche a API (`Ctrl+C`) e a janela do PowerShell, o que remove as variáveis. O banco
   `FiapCloudGames_Video` pode ser apagado depois.

**Atalho, se preferir:** em vez de gravar a tela, você pode narrar sobre o vídeo pronto. Gere uma cópia
sem áudio com
`ffmpeg -i docs/videos/FCG_FASE1.mp4 -an -c:v copy docs/videos/FCG_FASE1_sem_audio.mp4` e leia as falas do
[roteiro](ROTEIRO.md) acompanhando as legendas em `docs/videos/FCG_FASE1.srt`. O ritmo é o da voz
sintética, então exige ensaio.
