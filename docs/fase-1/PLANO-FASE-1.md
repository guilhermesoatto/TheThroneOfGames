# Plano: Tech Challenge FIAP Cloud Games, Fase 1

**Status:** aprovado em 27/11/2026, com uma alteração: **manter .NET 10** (D1). **Fase A concluída e aprovada** (resultado no fim do documento). Fase B em andamento: E3 e E4 concluídas; faltam E5 e E6.
**Data:** 27/11/2026
**Base de código:** `release/fase-2-monolito` (commit `70d22b1`). Branch de trabalho: `release/fase-1-monolito`.

---

## 1. Conclusão da avaliação

O código atual é uma boa base. Já tem JWT, EF Core com migrations, Swagger, Serilog, correlation id, middleware de erro e 57 testes unitários/E2E passando. **Ainda não atende a Fase 1:**

1. A **biblioteca de jogos adquiridos**, núcleo da fase, não está exposta na API. A lógica existe em `GameService`, mas nenhum endpoint a chama.
2. **Qualquer pessoa pode se cadastrar como Admin.**
3. Não há **Event Storming** nem **BDD/TDD** demonstrável.
4. O projeto está em **.NET 10**, e o PDF pede **.NET 8**. Decisão: **manter .NET 10** (ADR-006).

### O que o PDF pede

| Bloco | Obrigatório | Opcional |
|---|---|---|
| Funcional | Cadastro (nome, e-mail, senha forte), JWT, perfis Usuário e Admin, biblioteca, jogos, administração de usuários, promoções | |
| Arquitetura e dados | Monólito .NET 8, EF Core, migrations | MongoDB, Dapper |
| API | Controllers ou Minimal API, middleware de erros, logs estruturados, Swagger | GraphQL |
| Qualidade e DDD | Testes unitários, TDD ou BDD em 1 módulo, Event Storming, princípios DDD | Domain Storytelling |
| Entregáveis | Vídeo de até 15 min, documentação DDD (Miro ou equivalente), repositório com testes e README, relatório PDF/TXT | |

A entrega vale 90% da nota das disciplinas da fase. O relatório precisa de nome do grupo, participantes com usuário do Discord e os links da documentação, do repositório e do vídeo.

---

## 2. Decisões para aprovar

Responder **"aprovado"** aceita todas as recomendações.

| # | Decisão | Recomendação | Alternativa e consequência |
|---|---|---|---|
| D1 | Versão do .NET | **Decidido: .NET 10** (ADR-006). O [.NET 8 saiu de suporte em 10/11/2026](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/). | Risco: o PDF cita .NET 8. Confirmar com o professor no Discord e justificar no README e no vídeo. |
| D2 | Itens opcionais | **Fazer os 4**, em etapa separada, só depois de os obrigatórios estarem verdes. | Cortar opcionais não tira pontos. |
| D3 | Voz do vídeo | **Voz local "Microsoft Maria"** (pt-BR, offline, já testada). O motor de voz fica trocável. | Voz neural via `edge-tts`: tende a soar mais natural, mas é um cliente não oficial que envia o texto da narração a um serviço online da Microsoft. Ou narração humana com o roteiro. |
| D4 | Branch e commits | Criar **`release/fase-1-monolito`** a partir da Fase 2, com **commits locais** (são a evidência do TDD). A Fase 2 fica intacta. Sem push sem o seu pedido. | |
| D5 | Documentação DDD | **draw.io + PNG versionados no repositório** (equivalente ao Miro). | Quadro no Miro, usando a sua conta. |
| D6 | Instalações e dependências | Aprovar a lista da seção 11. | |
| D7 | Regras de negócio e nomes | Aprovar a seção 5. | |

**Sobre a voz simulada:** o PDF diz que um integrante do grupo grava ou que o grupo se divide para apresentar. Não fala em voz sintética. **Confirme no Discord se é aceita.** Se não for, o mesmo roteiro e o mesmo vídeo servem para narração humana.

**Informações que só você tem** (não bloqueiam o início): prazo de entrega, nome do grupo, participantes com usuário do Discord, e o material da disciplina de DDD. O PDF exige "diagramas conforme apresentado na disciplina", e eu não sei quais foram. O prazo define se os opcionais entram.

---

## 3. Matriz de requisitos

✅ atende · ⚠️ parcial · ❌ falta

| Requisito | Situação | Evidência ou o que falta |
|---|---|---|
| Cadastro por nome, e-mail e senha | ⚠️ | Dois endpoints (`register` e `pre-register`); e-mail não é único |
| Validação de e-mail e senha forte | ⚠️ | A senha é validada no serviço. O e-mail só é validado no `pre-register` |
| JWT | ✅ | Chave de exemplo versionada em `appsettings.json` |
| Dois níveis de acesso | ⚠️ | Os perfis existem, mas o cliente escolhe o próprio perfil |
| Usuário acessa a plataforma e a biblioteca | ❌ | `GET /api/game` só lista o catálogo. Não há aquisição nem biblioteca |
| Admin cadastra jogos | ⚠️ | O CRUD existe, sem regras no domínio |
| Admin administra usuários | ⚠️ | Lista, consulta, muda perfil, ativa e desativa. Não cria, edita nem exclui |
| Admin cria promoções | ⚠️ | Só grava desconto e validade. Título, descrição e jogos são fixos no código (`PromotionController.cs:73-75`). O preço não muda |
| Monólito | ✅ | |
| EF Core para usuários e jogos | ✅ | Há um segundo `DbContext` sem uso na aplicação |
| Migrations | ✅ | 3 migrations, sem mudança de modelo pendente |
| Controllers ou Minimal API | ✅ | Restam endpoints de exemplo (`value1`, `value2`) |
| Middleware de erros e logs estruturados | ⚠️ | Expõe a mensagem interna do erro. Os controllers de admin engolem exceções sem registrar log |
| Swagger | ⚠️ | Título "Minha Super Minimal API", contato "Seu Nome", sem descrição por endpoint, só em Development |
| Testes unitários das regras de negócio | ⚠️ | Parte só verifica se um tipo existe. Promoções sem teste |
| TDD ou BDD em um módulo | ❌ | Sem evidência |
| Event Storming (usuários e jogos) | ❌ | Não encontrei no repositório |
| Princípios DDD | ⚠️ | Jogo, compra e promoção são anêmicos; sem Value Objects; o Domain referencia o pacote do EF; a Application depende da Infrastructure; há modelos duplicados |
| *Opcional:* MongoDB, Dapper, GraphQL, Domain Storytelling | ❌ | |
| README completo | ⚠️ | Descreve a Fase 2 |
| Vídeo, documentação DDD, relatório da Fase 1 | ❌ | O relatório existente é da Fase 4, com o grupo ainda como `[INSERIR]` |

---

## 4. Falhas encontradas no código

Cada correção começa por um teste que reproduz a falha.

| # | Gravidade | Falha | Onde |
|---|---|---|---|
| F1 | Crítica | O cadastro público aceita `role=Admin`. O teste E2E atual usa exatamente isso, e passa | `UsuarioController.cs:48,87`; `UsuarioService.cs:120` |
| F2 | Crítica | Conta desativada pode se reativar: o token de ativação nunca é invalidado e `/activate` é anônimo | `UsuarioService.cs:53-59` |
| F3 | Crítica | E-mails duplicados são aceitos: não há checagem nem índice único no contexto em uso | `UsuarioService`, `MainDbContext` |
| F4 | Crítica | Excluir um jogo o apaga em cascata da biblioteca de todos | migration `UpdateMappings` |
| F5 | Alta | A resposta de erro 500 devolve a mensagem interna da exceção | `ExceptionMiddleware.cs:30` |
| F6 | Alta | Token de ativação inválido gera erro 500 em vez de 400 | `UsuarioService.cs:57` |
| F7 | Alta | O usuário comum não consegue trocar o próprio e-mail (recebe 403) | `UsuarioController.cs:158` |
| F8 | Alta | A consulta da biblioteca carrega as tabelas inteiras de compras e jogos em memória | `GameService.cs:88-93` |
| F9 | Alta | `System.Security.Cryptography.Pkcs` 10.0.0 tem vulnerabilidade HIGH ([GHSA-846f-f764-76mx](https://github.com/advisories/GHSA-846f-f764-76mx)). Vem do `MimeKit` (sem uso) e do `SqlClient`. O job `security-scan` está configurado para falhar nesse caso | `Infrastructure.csproj` |
| F10 | Média | Código e dependências sem uso: `AppDbContext`, `UserEntity`, classes `*Domain` e `Legacy`, `PurchaseService`, `ResiliencePolicies`, métricas de negócio nunca registradas, `MimeKit`, `BCrypt` | várias camadas |

F1 está confirmada por teste que passa, e F9 pela auditoria de pacotes. As demais vêm de leitura do código e das migrations, e serão confirmadas pelos testes de reprodução.

---

## 5. Regras de negócio propostas

O PDF não define estes pontos, e a governança do repositório proíbe adivinhar regras de negócio.

| # | Regra proposta |
|---|---|
| R1 | O cadastro público sempre cria perfil Usuário. O primeiro Admin vem de um seed com credenciais em variável de ambiente. Só um Admin promove outro |
| R2 | E-mail único, sem diferenciar maiúsculas de minúsculas |
| R3 | Aquisição imediata, sem gateway de pagamento. O preço pago fica registrado |
| R4 | O mesmo usuário não adquire o mesmo jogo duas vezes (índice único) |
| R5 | Jogo indisponível não pode ser adquirido, mas continua na biblioteca de quem já tem. "Excluir" passa a indisponibilizar |
| R6 | Promoção tem título, desconto inteiro de 1% a 90%, início antes do fim e pelo menos um alvo. O alvo combina categorias (gênero), fornecedores e jogos escolhidos *(revisada na E3)* |
| R7 | Com várias promoções ativas, vale o maior desconto, sem somar |
| R8 | Preço maior ou igual a zero, sem valor máximo. Nome de jogo único *(revisada na E3)* |
| R9 | Token de ativação de uso único. Conta desativada só é reativada por Admin |
| R10 | Sem serviço de e-mail, o token de ativação volta na resposta apenas no ambiente de demonstração, por configuração |

R11 a R18 foram decididas na revisão do modelo e estão no [documento de domínio](ddd/README.md).

**Agregados:** `Usuario`, `Jogo`, `Promocao` e `Biblioteca` (termo novo no glossário). Os nomes ficam em português: o glossário do repositório proíbe `GameEntity` e `UserEntity`. `Pedido` fica fora da Fase 1. As renomeações de tabelas usam **migrations novas**, sem editar as já existentes.

---

## 6. Etapas de execução

Tamanho relativo: P, M, G. A governança exige sua aprovação ao fim de cada fase, por isso há **4 pontos de aprovação**.

### Fase A: Fundação
| Etapa | Entrega | Tam. | Pronto quando |
|---|---|---|---|
| E0 Preparação | Branch, ADR-006, `prd-fase1.json`, `CONTEXT.md` atualizado (hoje descreve pastas `GameStore.*` que não existem nesta branch) | P | O PRD passa no `validate-prd.js` |
| E1 Base .NET 10 | CI só com build, testes e segurança (sem publicar imagem), compose sem segredos versionados, remoção de F10, correção de F9 | M | Build ok, testes verdes (inclusive integração com SQL real) e auditoria sem HIGH/CRITICAL |
| E2 Segurança e bugs | F1 a F7, com teste antes da correção | M | Cada falha tem teste que falhava e passou |

**Aprovação 1**

### Fase B: Domínio e funcionalidades
| Etapa | Entrega | Tam. | Pronto quando |
|---|---|---|---|
| E3 Event Storming | Fluxos de criação de usuário e de jogo (obrigatórios), mais aquisição e promoção; linguagem ubíqua | M | Você revisa o modelo **antes** da refatoração |
| E4 Refatoração DDD | Value Objects (`Email`, `Senha`, `Preco`, `Desconto`, `PeriodoDeVigencia`), agregados com invariantes, `Result<T>`, eventos de domínio, Domain sem NuGet, Application sem referência à Infrastructure | G | Testes de arquitetura (ArchUnitNET) verdes |
| E5 Biblioteca e promoções | Adquirir, listar a biblioteca, listar disponíveis; promoção completa aplicada ao preço; administração completa de usuários; catálogo paginado com filtros. **BDD** (Reqnroll, Gherkin em português) na Biblioteca e **TDD** em Value Objects e cálculo de preço | G | Cenários verdes e histórico de commits mostrando teste vermelho e depois verde |
| E6 Qualidade da API | Erros em `ProblemDetails` num único middleware, logs com `traceId`, `correlationId` e usuário, sem senha ou token; Swagger com descrições, exemplos e códigos de resposta; métricas de negócio no Grafana | M | Nenhum `try/catch` repetido nos controllers e Swagger revisado |

F8 fica para as etapas E7 e E8, para medir o antes e o depois.

**Aprovação 2**

### Fase C: Provas de uso e opcionais
| Etapa | Entrega | Tam. | Pronto quando |
|---|---|---|---|
| E7 Uso via Swagger e carga | Seções 7 e 8, com medição de linha de base | M | Roteiro de uso 100% verde e relatório de carga gerado |
| E8 Opcionais | **Dapper** na consulta da biblioteca; **GraphQL** (HotChocolate) para jogos com filtros dinâmicos; **MongoDB** como registro dos eventos de domínio, com SQL Server e EF Core como fonte principal; **Domain Storytelling** | G | Testes de cada item e carga repetida com comparação |

Na biblioteca, F8 é corrigida primeiro com uma consulta EF adequada. Depois o Dapper é medido contra essa versão. Assim o ganho do Dapper não se mistura com a correção do bug, e o relatório mostra o número real, mesmo que seja pequeno.

**Aprovação 3**

### Fase D: Entrega
| Etapa | Entrega | Tam. | Pronto quando |
|---|---|---|---|
| E9 Documentação | Event Storming final, mapa de contexto, diagramas de agregados e camadas, README novo | M | Um clone limpo roda seguindo só o README |
| E10 Vídeo e relatório | Roteiro, MP4 narrado, legendas, relatório em PDF | M | Vídeo com menos de 15:00 |

**Aprovação 4**

---

## 7. Teste simulando uso pelo Swagger

Um script Playwright usa o **Swagger UI** como uma pessoa usaria (*Authorize*, *Try it out*, *Execute*). Ele confere o status HTTP de cada passo e interrompe se algo divergir. O mesmo script serve de ensaio e de base para a gravação.

| # | Ação | Esperado |
|---|---|---|
| 1 | Cadastro com e-mail inválido | 400 |
| 2 | Cadastro com senha fraca | 400 |
| 3 | Cadastro tentando enviar perfil Admin | conta criada como Usuário |
| 4 | Cadastro válido | 200, com o token de ativação *(a conta fica pendente; o plano previa 201)* |
| 5 | Mesmo e-mail de novo | 409 |
| 6 | Login antes de ativar | 401 |
| 7 | Ativar e depois reutilizar o token | 200 e depois 400 |
| 8 | Login e *Authorize* | 200 com JWT |
| 9 | Rota de admin sem token e como Usuário | 401 e 403 |
| 10 | Admin cria jogo, depois tenta preço negativo | 201 e 400 |
| 11 | Admin cria promoção | 201 |
| 12 | Usuário vê o preço promocional e adquire; tenta de novo | 201 e 409 |
| 13 | Usuário consulta a biblioteca | 200 com o jogo |
| 14 | Admin desativa o usuário, que tenta entrar e se reativar | 401 no login e 400 na reativação |
| 15 | Localizar no log o `x-correlation-id` de uma resposta de erro | log correspondente |

---

## 8. Teste de carga

O Swagger UI não serve para gerar carga. Por isso o **k6** chama os mesmos endpoints publicados no contrato OpenAPI. A visualização fica no painel web do k6 (exporta HTML) e no **Grafana** que já existe no projeto (requisições, latência, erros, CPU e memória).

| Perfil | Carga | Duração aproximada | Objetivo |
|---|---|---|---|
| Smoke | 1 usuário virtual | 30 s | Validar o script |
| Carga | rampa de 0 a 50 | 5 min | Uso esperado |
| Estresse | degraus de 50 a 300 | 8 min | Achar o ponto de degradação |
| Pico | 10, 200, 10 | 2 min | Medir a recuperação |
| Demonstração | rampa até 50 | 90 s | Gravar no vídeo |

- **Mix com pausas entre ações:** 60% catálogo, 20% biblioteca, 10% aquisição, 7% login, 3% cadastro e ativação.
- **Massa de dados:** cerca de 100 jogos, um grupo de usuários e bibliotecas já preenchidas.
- **Metas iniciais, a calibrar na linha de base:** erros abaixo de 1% (409 esperado não conta); p95 de leitura abaixo de 300 ms; aquisição abaixo de 500 ms; login abaixo de 800 ms. O login usa CPU de propósito (PBKDF2 com 100 mil iterações) e é medido à parte.
- **Concorrência:** várias requisições simultâneas do mesmo usuário para o mesmo jogo devem resultar em **uma** aquisição e 409 nas demais. Ao final, a base não pode ter duplicatas.
- **Limite dos números:** gerador, API e banco rodam na mesma máquina (12 CPUs lógicas, 15,7 GB). Os resultados servem para comparar versões, não para estimar capacidade em produção. O teste roda somente contra o ambiente local.

---

## 9. Vídeo com voz simulada

**É viável.** A voz "Microsoft Maria Desktop" (pt-BR) gerou nesta máquina um áudio de teste de 17 s, e o `ffmpeg` está instalado. A branch `release/fase-4-kubernetes` já tem uma base reaproveitável: `tools/record-delivery.js` (Playwright com narração) e `tools/win-tts.ps1`. A montagem de ponta a ponta ainda precisa ser testada nesta fase.

**Fluxo:** roteiro (fonte única de cena, fala e ação) → um áudio por fala → Playwright executa cada cena no ritmo do áudio → `ffmpeg` junta tudo → `ffprobe` confere a duração → legendas `.srt` geradas do mesmo texto.

**Privacidade:** o script da Fase 4 grava a tela inteira, o que pode capturar notificações e janelas pessoais. A proposta é gravar **só a área do navegador**. Resultados de testes, cobertura, código, logs e relatório de carga serão exibidos como páginas no navegador.

### Estrutura do roteiro (alvo de 14:00)

| Tempo | Cena | Requisito demonstrado |
|---|---|---|
| 00:00–00:45 | Abertura: problema, objetivo e grupo | Contexto |
| 00:45–02:30 | Event Storming de usuários e jogos, linguagem ubíqua, diagramas | DDD e documentação |
| 02:30–03:30 | Monólito em camadas, agregados e Value Objects no código | Arquitetura e DDD |
| 03:30–04:15 | Modelo EF Core, migrations e tabelas | Persistência |
| 04:15–08:15 | Roteiro de uso no Swagger (seção 7) | Cadastro, JWT, perfis, biblioteca, administração e promoções |
| 08:15–09:00 | Respostas de erro e logs com correlation id | Middleware e logs |
| 09:00–10:15 | Testes, cenários BDD, histórico TDD e cobertura | Qualidade |
| 10:15–12:15 | k6 com Grafana (execução curta) e comparação antes/depois | Carga |
| 12:15–13:30 | GraphQL, Dapper, estrutura do MongoDB e Domain Storytelling | Opcionais (a estrutura do MongoDB passa a ser obrigatória no vídeo se ele for usado) |
| 13:30–14:00 | Encerramento e links | Entregáveis |

O texto completo da narração será escrito na E10, quando endpoints e resultados forem definitivos. Se os opcionais forem cortados, a cena deles sai.

---

## 10. Entregáveis e responsabilidades

| Eu preparo | Só você faz |
|---|---|
| Código, testes e migrations | Confirmar no Discord o .NET e a voz sintética |
| Documentação DDD e README | Informar prazo, grupo e usuários do Discord |
| Scripts e relatórios de uso e de carga | Revisar o vídeo e subir no YouTube (ou outro serviço) |
| Roteiro, MP4 e legendas | Garantir o acesso dos avaliadores ao repositório |
| Relatório em PDF para você completar e revisar | Postar o relatório na plataforma na data |

Commit, push e merge só acontecem com o seu pedido. A evidência de TDD depende do histórico de commits, então aprovar este plano autoriza **commits locais** na branch da Fase 1. Push continua dependendo de pedido seu.

---

## 11. Pré-requisitos e instalações

Antes de cada download eu informo arquivo, origem e tamanho e aguardo a sua confirmação. Antes de adicionar cada pacote, faço a auditoria de vulnerabilidades e confiro a licença.

| Item | Para quê | Situação atual |
|---|---|---|
| `System.Security.Cryptography.Pkcs` 10.0.15 (nuget.org, 1,1 MB) | Corrigir F9 | Download autorizado em 27/11/2026 |
| Docker Desktop | SQL Server, MongoDB, Prometheus e Grafana | Instalado, mas parado: precisa ser iniciado |
| k6 (winget ou imagem `grafana/k6`) | Carga | Não instalado |
| Playwright e Chromium (npm) | Uso via Swagger e gravação | A instalar ou conferir em `tools/` |
| ffmpeg e voz pt-BR | Vídeo | Disponíveis |
| Pacotes NuGet novos: Reqnroll, ArchUnitNET, Dapper, HotChocolate, MongoDB.Driver | BDD, arquitetura e opcionais | A adicionar |
| `edge-tts` (pip) | Só se escolher a voz neural | Não encontrado |

---

## 12. Riscos

| Risco | Mitigação |
|---|---|
| Avaliador não aceitar .NET 10 no lugar do .NET 8 pedido | ADR-006, justificativa no README e no vídeo, confirmação no Discord |
| Voz sintética não ser aceita | Narração humana com o mesmo roteiro |
| Prazo curto | Obrigatórios primeiro; opcionais são cortáveis |
| A refatoração DDD quebrar o que funciona | Testes de comportamento antes de mexer, em passos pequenos |
| Vídeo passar de 15 min | Alvo de 14:00 e verificação automática |
| Falha durante a gravação | Ensaio completo com o script antes de gravar |
| Segredos no repositório (há senhas de desenvolvimento no `docker-compose.yml`) | Mover para `.env` fora do Git e revisar o histórico antes de abrir o repositório |

---

## 13. Critérios de pronto

Situação em 29/11/2026. A matriz da seção 3 retrata o código **antes** do trabalho.

- [x] Cada requisito obrigatório da seção 3 em ✅, com teste ou evidência no vídeo *(o relatório está no último item)*
- [x] F1 a F10 resolvidas
- [x] Testes unitários, BDD, arquitetura, integração e E2E verdes
- [x] Auditoria de pacotes sem HIGH/CRITICAL
- [x] Roteiro de uso no Swagger 100% verde
- [x] Relatório de carga com linha de base e comparação
- [ ] Event Storming de criação de usuários e de jogos, com os diagramas da disciplina *(os diagramas estão prontos; falta compará-los com o material da disciplina, que não foi recebido)*
- [x] README validado em um clone limpo
- [x] Vídeo com menos de 15:00
- [ ] Relatório com grupo, participantes, Discord e links *(falta o link do vídeo)*

---

## Resultado da Fase A (27/11/2026)

As seções 1, 3 e 4 e o anexo abaixo registram o **diagnóstico inicial**, antes das correções.

| Item | Resultado |
|---|---|
| F1 a F7 | Corrigidas. Cada uma tem teste que falhava antes, em commit separado da correção |
| F8 | Pendente de propósito (E7 e E8, com medição antes e depois) |
| F9 | Corrigida com `System.Security.Cryptography.Pkcs` 10.0.15. Auditoria sem pacotes vulneráveis nos 9 projetos |
| F10 | Código e pacotes sem uso removidos, além de 5 testes que não verificavam comportamento |
| Testes | 87 passam: 16 de domínio, 40 de aplicação, 4 de infraestrutura, 18 E2E e 9 de integração em SQL Server Express |
| API real | 14 verificações em `127.0.0.1` com SQL Express: todas corretas. Sem chave JWT a API não sobe; senhas e tokens não apareceram no log |
| Lint | `dotnet format --verify-no-changes` passa |
| Não verificado | GitHub Actions (nada foi enviado ao remoto); imagem Docker e `docker compose up` (Docker parado; só `docker compose config` foi validado); Swagger no navegador |

**Limitações conhecidas, a tratar na Fase B:**

- O token de ativação ainda volta na resposta em qualquer ambiente (R10, previsto na E6).
- Um JWT já emitido continua válido até expirar (2 h), mesmo que a conta seja desativada **ou o perfil de administrador seja retirado** (os dois casos reproduzidos em teste). **Na revisão do modelo, o Domain Expert decidiu manter assim (R12): é um risco aceito.**

**Falhas encontradas depois da aprovação da Fase A**, ao revisar o modelo. Serão corrigidas na E4, com teste antes:

| # | Gravidade | Falha | Causa |
|---|---|---|---|
| F11 | Alta | A API grava preço negativo (testado: -0,40) e aceita desconto de -40% e 140%. Fere R6 e R8 | `[Range(0, 1000)]` e `[Range(0, 1)]` em campo `decimal` arredondam o valor para inteiro antes de comparar |
| F12 | Alta | Atualizar um jogo excluído sem enviar `isAvailable` o torna disponível de novo. É uma lacuna da correção de F4 | `GameDTO.IsAvailable` tem `true` como padrão, e a atualização copia o campo |

---

## Resultado da E4 (refatoração DDD)

| Item | Resultado |
|---|---|
| TDD | 4 ciclos no domínio, cada um com um commit só de testes (que não compilava) seguido do commit da implementação |
| Camadas | API → Infrastructure → Application → Domain, cobrado por testes de arquitetura; Domain e Application sem pacotes |
| Migration `DomainModel` | Escrita à mão, porque o EF propunha apagar as tabelas. Testada com dados no esquema anterior; o esquema final é igual ao gerado pelo modelo |
| F11, F12 | Corrigidas, com testes que falhavam na API anterior |
| F13 (nova) | O token de ativação aparecia no log (mensagens internas do ASP.NET com a URL completa). Corrigida e conferida na API em execução |
| Testes | 190 passam: 90 de domínio, 33 de aplicação, 12 de infraestrutura, 32 E2E, 14 de integração em SQL Server Express e 9 de arquitetura |
| API real | 18 verificações em `127.0.0.1`: todas corretas |

**Mudanças no contrato da API:** o jogo tem `supplier` e não aceita `isAvailable` no cadastro ou na atualização; `POST /api/admin/game/{id}/enable` o reativa. A promoção usa `title`, `discountPercent` (inteiro), `startsAt`, `endsAt`, `categories`, `suppliers` e `gameIds`; `DELETE` a encerra. Erros de regra respondem `problem+json` com `code` e `correlationId`.

**Ainda sem endpoint:** aquisição e biblioteca (E5). O domínio já as implementa.

---

## Resultado da E5 e da E6 (fim da Fase B)

**Fase B aprovada pelo Domain Expert em 27/11/2026** (ADR-008 e ADR-009).

| Item | Resultado |
|---|---|
| BDD | 17 cenários da biblioteca (23 casos), em português, executados pela API HTTP com Reqnroll. Ficaram em commit vermelho antes da implementação |
| Biblioteca | Adquirir pelo preço vigente, listar os meus jogos e listar os que ainda posso adquirir |
| Catálogo | Preço vigente, filtros por nome, gênero e fornecedor, e páginas de até 100 itens |
| Administração de usuários | Cadastrar (a conta nasce ativa), editar, excluir (desativa), trocar o perfil, desativar e reativar |
| F8 | Resolvida pelo desenho: a biblioteca busca só os jogos do usuário e o catálogo é paginado no banco. **A medição de antes e depois continua prevista para a E7 e a E8** |
| Erros | Todos em `problem+json` com `correlationId` e `traceId`, inclusive 401, 403, 404 e corpo inválido |
| Logs e métricas | O log leva o ID do usuário. `/metrics` conta eventos de domínio e logins recusados. O painel do Grafana passou a consultar o monólito |
| R10 | O token de ativação só volta na resposta com `Activation:ExposeTokenInResponse` ligado (desenvolvimento e `docker compose`) |
| Swagger | Nome e descrição reais, seções na ordem de uso, resumos, exemplos preenchidos, cadeado só nas rotas protegidas e tipos de resposta corretos. A instrução do **Authorize** foi corrigida: ela pedia para digitar o prefixo `Bearer`, que a tela já acrescenta |
| Testes | 249 passam: 90 de domínio, 38 de aplicação, 12 de infraestrutura, 9 de arquitetura, 85 da API (inclui o BDD) e 15 de integração em SQL Server Express |
| Verificações | Lint sem diferenças, compilação sem avisos, auditoria sem pacotes vulneráveis e modelo igual às migrations |
| API real | 47 verificações em `127.0.0.1` com SQL Express: todas corretas. Com 20 pedidos ao mesmo tempo, só um é aceito (aquisição do mesmo jogo em 5 rodadas, cadastro do mesmo e-mail e do mesmo jogo) |
| Swagger no navegador | Cadastro, ativação, login, **Authorize** e consulta ao catálogo feitos pelo "Try it out" |

**Falhas encontradas pela verificação na API real**, que os testes em memória não alcançavam. Foram corrigidas com um teste de integração antes:

| # | Gravidade | Falha | Causa |
|---|---|---|---|
| F14 | Alta | Em duas gravações simultâneas, o e-mail do usuário ia para o log | A mensagem do SQL Server repete o valor duplicado, e a exceção era registrada em três pontos |
| F15 | Média | O log mostrava erro 500 quando o cliente recebia 409 | O resumo da requisição ficava depois do tratamento de exceções |

**Mudanças no contrato da API desde a E4:** `GET /api/game` devolve uma página (`items`, `page`, `pageSize`, `totalItems`, `totalPages`), e cada item traz `price`, `currentPrice`, `discountPercent` e `promotionId`. Novos: `GET /api/library`, `GET /api/library/available`, `POST /api/library/{gameId}`, `POST`, `PUT {id}` e `DELETE {id}` em `/api/admin/user-management`.

**Não verificado:** imagem Docker e `docker compose up` (Docker parado), painel no Grafana (só o JSON foi validado) e GitHub Actions (nada foi enviado ao remoto).

---

## Resultado da Fase C (E7 e E8)

**Fase C aprovada pelo Domain Expert em 28/11/2026** (ADR-010 e ADR-011).

| Item | Resultado |
|---|---|
| Uso pelo Swagger | 15 de 15 passos pelo **Try it out**, com **Authorize** e a linha do log encontrada pelo correlation id ([evidência](evidencias/uso-swagger.md)). O cadastro válido responde 200, e não 201 como o plano previa |
| Carga | Todos os perfis dentro das metas, sem falhas, duplicatas, 5xx ou erros no log. No estresse, com 300 usuários virtuais, foram mais de 82 mil pedidos. **O ponto de degradação não foi alcançado até 300** ([evidência](evidencias/carga.md)) |
| Disputa | 10 rodadas de 20 pedidos simultâneos: uma aquisição e 19 respostas 409 em cada uma, sem duplicatas |
| Painel | Prometheus e Grafana próprios do teste (`docker-compose.carga.yml`), observando a API no computador ([imagem](evidencias/painel-demonstracao-grafana.png)). Sem acesso anônimo: no Grafana 10.2, ele não enxerga painéis carregados por arquivo |
| Dapper | A consulta da biblioteca existe em EF Core (padrão) e em Dapper (`Biblioteca:Consulta`), e um teste com SQL Server exige o mesmo resultado das duas |
| GraphQL | Catálogo somente leitura, com o mesmo caso de uso, o mesmo JWT e filtros combináveis. A consulta abusiva é recusada sem executar. A tela e a leitura do esquema só ligam em desenvolvimento ou por configuração, sem CDN e sem telemetria |
| MongoDB | Cópia dos eventos de domínio, em segundo plano: a API funciona sem o Mongo e não espera por ele. Sob carga, 1.793 aquisições no SQL Server e 1.793 eventos no Mongo, nenhum com e-mail ([estrutura](evidencias/mongodb.md)) |
| Domain Storytelling | Duas histórias, no [documento de domínio](ddd/README.md) |
| Testes | 273 passam: 93 de domínio, 38 de aplicação, 12 de infraestrutura, 9 de arquitetura, 94 da API (com BDD e GraphQL) e 27 de integração, em SQL Server e MongoDB |
| Verificações | Lint sem diferenças, compilação sem avisos, auditorias do NuGet e do npm sem vulnerabilidades, modelo igual às migrations |

### Consulta da biblioteca (F8)

Somente `GET /api/library`, com 20 usuários virtuais sem pausa por 60 s e bibliotecas de 50 jogos.

| Versão | Pedidos por segundo | p95 |
|---|---|---|
| Antes: pelos agregados, em duas consultas (versão da E5) | 1.775 | 19,7 ms |
| EF Core com um JOIN só das colunas usadas (**padrão**) | 2.346 a 2.578 | 13,0 a 14,0 ms |
| Dapper | 3.041 a 3.212 | 10,2 a 10,8 ms |

EF e Dapper foram medidos duas vezes cada, alternados; o "antes", uma vez. Pela média das duas rodadas,
a nova consulta em EF rende cerca de 39% mais pedidos que a anterior, e o Dapper, cerca de 27% mais que
o EF. O Dapper exige um SQL mantido à mão, que só funciona no SQL Server; por isso o padrão continua o EF. **A F8 original, que carregava as
tabelas inteiras, não tem medição sob carga:** na Fase 2, só os testes chamavam essas consultas.

### Carga repetida com o código final

| Perfil | p95 de leitura na linha de base | p95 de leitura no código final |
|---|---|---|
| carga | 13,1 ms | 25,2 ms e, na repetição, 12,0 ms |
| estresse | 17,4 ms | 20,3 ms |
| pico | 12,7 ms | 9,0 ms |

No uso misto **não há diferença consistente**: a variação entre execuções na mesma máquina chega a
13 ms, e todos os valores ficam muito abaixo da meta de 300 ms. O efeito da E8 aparece no teste
isolado da biblioteca.

### Corrigido durante a fase

- A mensagem de senha fraca não ligava o último item com "e".
- A regra do `.gitignore` para a chave do Google Cloud estava em UTF-16 e não valia. Nenhum commit
  tem um arquivo com esse nome.
- A tela do GraphQL transformava o endereço relativo em `https://graphql` ao salvar as configurações.
- O pacote do HotChocolate acrescentava um `using` global que causava conflito de nomes no código do
  Swagger; ele foi desligado.

### Dependências novas

Dapper 2.1.100 (Apache-2.0), HotChocolate.AspNetCore 16.7.7 (MIT) e MongoDB.Driver 3.14.1
(Apache-2.0). A tela do GraphQL, `ChilliCream.Nitro.App`, vem junto com o HotChocolate e usa a
**ChilliCream License 1.0**: o uso é gratuito, mas não é código aberto. O driver do MongoDB que já
estava no computador (3.4.0) traz uma dependência com vulnerabilidade alta, por isso a versão nova.

**Não verificado:** `docker compose up` do ambiente completo (as imagens da API e do SQL Server não
foram baixadas), o painel do ambiente completo e o GitHub Actions (nada foi enviado ao remoto; o job
de integração ganhou um MongoDB).

---

## Resultado da Fase D (E9 e E10, 29/11/2026)

**Fase D aprovada pelo Domain Expert em 29/11/2026** (Aprovação 4, ADR-012). O `reflect.py` não
aceita a fase `7-observability`, por isso a decisão foi registrada à mão.

| Item | Resultado |
|---|---|
| Documentação (E9) | README novo, quadro das camadas, MongoDB no mapa de contexto. Documentos de outras fases foram para `docs/fases-anteriores` |
| Clone limpo | Seguindo só o README, em um banco novo: 14 de 14 passos do primeiro acesso, 246 testes sem serviços, 15 de 15 passos pelo Swagger e 24 testes de integração sem MongoDB |
| Testes | 273 passam, com SQL Server e MongoDB reais, executados na gravação final. Cobertura de linhas: Domain 96%, Application 96,2%, Infrastructure 95,2% e API 98% |
| Vídeo (E10) | **11 min 2 s**, 1920 x 1080, voz sintética, 49 falas e legendas. Grava só a área do navegador ([roteiro](video/ROTEIRO.md)). O MP4 e o `.srt` ficam em `docs/videos`, fora do Git |
| Relatório | `tools/generate-relatorio.js --phase=1` gera o PDF. **O link do vídeo ainda está pendente** |
| Verificações | Auditorias do NuGet e do npm sem vulnerabilidades e formatação sem diferenças |
| Imagens (M-08) | As duas imagens do `Dockerfile` da API estão fixadas por digest. Foi removido o `Dockerfile` da raiz, que não era usado e rodava como root, junto com a etapa dele na CI; o compose deixou de instalar plugins do Grafana ao subir |

**No vídeo:** a carga roda ao vivo no Grafana (perfil de demonstração, dentro das metas, sem
duplicatas, 5xx ou erros no log), e os documentos do MongoDB são lidos na hora. Somam 36 s os
trechos sem fala acima de 4 s; o maior tem 12 s, enquanto o teste de carga termina.

| Cena | Início |
|---|---|
| Abertura | 00:00 |
| Event Storming e linguagem ubíqua | 00:35 |
| Arquitetura e código | 02:03 |
| Persistência com EF Core | 02:57 |
| Uso pelo Swagger | 03:22 |
| Erros e logs | 05:40 |
| Testes, BDD e TDD | 06:08 |
| Teste de carga | 06:59 |
| GraphQL, Dapper, MongoDB e Domain Storytelling | 09:22 |
| Encerramento | 10:44 |

### Carga com o código da entrega

| Perfil | VUs (máx.) | Pedidos | p95 de leitura | p95 de aquisição |
|---|---|---|---|---|
| carga | 50 | 12.249 | 14,0 ms | 19,8 ms |
| estresse | 300 | 82.770 | 11,9 ms | 17,8 ms |
| pico | 200 | 9.054 | 8,2 ms | 10,5 ms |
| demonstração | 50 | 3.485 | 11,5 ms | 17,2 ms |

Também passaram o `smoke` e a disputa pela mesma aquisição (uma aquisição por rodada, nas 10
rodadas). Não houve falhas, duplicatas nem respostas 5xx, e até 300 usuários virtuais a degradação
não foi alcançada. Imagens do Grafana: [estresse](evidencias/painel-estresse-entrega.png) e
[demonstração](evidencias/painel-demonstracao-entrega.png). Todas as rodadas estão no
[relatório de carga](evidencias/carga.md).

### Documentação conferida

- 46 links locais em 44 documentos, sem nenhum quebrado.
- Configurações, porta local, validade do JWT, limite por página e contagem de cenários BDD conferem
  com o código.
- Nos 18 documentos gravados no MongoDB durante o vídeo, os campos e os índices são os descritos, e
  não há e-mail, nome nem token.
- O arquivo do `docker compose` completo não tem erro de configuração.

### Corrigido durante a fase

- O README indicava a pasta errada para as migrations.
- O relatório de carga mostrava "0.0 ms" para uma operação sem amostra e repetia o título da disputa.
- O Grafana desenhava um ponto a cada 15 s, embora a API seja coletada a cada 5 s.

### Segredos no repositório

Verificação completa em 29/11/2026, a pedido do Domain Expert, nas 2.060 versões de arquivo das 13
branches e de todo o histórico. **Não foi encontrado token válido nem senha importante**, e nada
precisou ser removido.

- Os valores com formato de credencial são exemplos públicos: a chave do emulador de armazenamento
  do Azure e o token de exemplo do jwt.io.
- Os `secrets.yaml` do Kubernetes têm marcadores para preencher e padrões de desenvolvimento.
- As demais senhas e chaves são de desenvolvimento, de demonstração ou de contas fictícias de teste.
  Não há connection string para servidor fora da máquina ou do cluster.

Isso substitui a recomendação do ADR-012 de tratar como expostas as senhas e chaves de fases
anteriores; só é preciso trocar um desses valores se ele for usado em outro lugar. A verificação lê
os arquivos: não testa credenciais contra os serviços nem alcança o que está nas configurações do
GitHub.

### Envio ao GitHub (29/11/2026)

A pedido do Domain Expert, a branch `release/fase-1-monolito` foi enviada. O repositório é público,
e os links de documentação e de repositório do relatório abrem sem login. No commit `ed081ae`, os
[8 jobs da CI passaram](https://github.com/guilhermesoatto/TheThroneOfGames/actions/runs/46303065368):
build, formatação, testes unitários, composição e métricas, integração com SQL Server e MongoDB,
E2E, segurança e CodeQL.

**Não verificado:** a construção da imagem da API e o `docker compose up` completo (as imagens do SQL
Server e do .NET não foram baixadas) e os alertas do CodeQL, que só aparecem para quem tem acesso à
aba Security.

**Pendente para a entrega:** publicar o vídeo e informar o link; conferir no PDF final o grupo, o
nome e o usuário do Discord, que vieram do gerador de relatórios já existente; informar o prazo,
comparar os diagramas com o material da disciplina de DDD e confirmar, no Discord, o .NET 10 e a voz
sintética.

### Pacote com falha nova (17/12/2026)

Em 10/12, o aviso [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) (gravidade
alta, negação de serviço) passou a valer para o `Microsoft.Bcl.Cryptography` 10.0.0 a 10.0.15. O
pacote chega pelo `JwtBearer` e atingia 4 dos 10 projetos, o que faria a CI reprovar o próximo envio.

A versão **10.0.16**, que corrige, foi fixada no projeto da API, com a autorização do Domain Expert.
O único download foi o desse pacote (770 KB, nuget.org, Microsoft, licença MIT). Depois da troca, a
auditoria mostra 10 de 10 projetos sem vulnerabilidade, a compilação sai sem avisos, a formatação está
correta e passam 270 testes (sem os 3 do MongoDB, que a CI executa).

**Não feito:** a Microsoft publicou em 10 a 12/12 outras correções de segurança do .NET (10.0.16), que
valem para o runtime 10.0.11 instalado e para as imagens do `Dockerfile`, fixadas por digest antes
delas. Nem o .NET do computador nem esses digests foram atualizados.

---

## Anexo: o que foi verificado

| Verificação | Resultado |
|---|---|
| `dotnet test TheThroneOfGames.sln` | 57 passaram (15 de domínio, 32 de aplicação, 5 de infraestrutura, 5 E2E). 6 de integração falharam |
| Causa das falhas de integração | Erro de conexão com o SQL Server; o padrão é `localhost,1433` e o Docker está parado. **Não foram validados contra um SQL real** |
| `dotnet ef migrations has-pending-model-changes` | Sem mudanças pendentes |
| Auditoria de pacotes | 1 pacote com avisos HIGH e moderado (F9) |
| Voz pt-BR local | Áudio de 17 s gerado |
| **Não verificado** | API em execução e Swagger no navegador; situação do GitHub Actions (`gh` não instalado); consulta ao ChromaDB prevista na governança |

Nesta análise, o único arquivo criado no repositório foi este plano, ainda sem commit.
