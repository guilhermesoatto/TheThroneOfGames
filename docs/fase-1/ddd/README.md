# Modelo de domínio: FIAP Cloud Games, Fase 1

> **Situação: modelo aprovado em 27/11/2026 (E3), implementado no código (E4) e exposto pela API
> (E5), com os cenários BDD da Biblioteca em execução.**

## Decisões do Domain Expert (27/11/2026)

**Modelo aprovado** com as decisões abaixo. As regras R1 a R18 completas estão no
[PRD](../../ai/tasks/prd-fase1.json).

| Assunto | Decisão | Regra |
|---|---|---|
| Excluir usuário | A conta é apenas desativada; nada é apagado | R11 |
| Login já feito | Continua valendo até expirar, no máximo 2 h, mesmo com a conta desativada ou o perfil de admin retirado. **Risco aceito** (não era a recomendação) | R12 |
| Cadastro pelo Admin | A conta nasce ativa, com perfil e senha definidos pelo Admin | R13 |
| Admin sobre a própria conta | Não se desativa nem se rebaixa | R14 |
| Preço do jogo | De zero para cima, **sem valor máximo** | R8 |
| Alvo da promoção | Categorias (o gênero), fornecedores e jogos escolhidos, **podendo misturar** | R6 |
| Fornecedor | Nome digitado no cadastro do jogo | R6 |
| Vigência e centavos | Vale do início até antes do fim; meio centavo sobe | R15 |
| Excluir promoção | Encerra sem apagar | R16 |
| Jogo excluído | Só volta por ação explícita | R17 |
| Admin e aquisição | **O Admin não adquire jogos**; usa uma conta de perfil Usuário | R18 |

**Premissas assumidas na implementação**, a corrigir se estiverem erradas:

- O fornecedor é **opcional**: os jogos já cadastrados não têm um. Jogo sem fornecedor não entra em
  promoção por fornecedor.
- Categoria e fornecedor são comparados sem diferenciar maiúsculas e sem espaços nas pontas. A
  promoção pode citar um que ainda não tenha jogos.
- "Conta de perfil Usuário" para o Admin comprar é uma **segunda conta, com outro e-mail**, porque
  cada conta tem um perfil e o e-mail é único.

## Quadros

Notação de Event Storming: laranja é evento de domínio, azul é comando, amarelo é agregado, amarelo
claro é ator, lilás é política, verde é modelo de leitura, rosa é sistema externo e vermelho é
hotspot. Laranja tracejado indica uma recusa.

### 1. Visão geral

![Big Picture](diagramas/01-es-big-picture.svg)

### 2. Criação de usuários (obrigatório)

![Event Storming da criação de usuários](diagramas/02-es-criacao-de-usuarios.svg)

### 3. Criação de jogos (obrigatório)

![Event Storming da criação de jogos](diagramas/03-es-criacao-de-jogos.svg)

### 4. Perfil e administração de usuários

![Event Storming da administração de usuários](diagramas/04-es-administracao-de-usuarios.svg)

### 5. Promoções

![Event Storming das promoções](diagramas/05-es-promocoes.svg)

### 6. Aquisição e biblioteca

![Event Storming da aquisição](diagramas/06-es-aquisicao-e-biblioteca.svg)

### 7. Mapa de contexto

![Mapa de contexto](diagramas/07-mapa-de-contexto.svg)

### 8. Agregados

![Agregados](diagramas/08-agregados.svg)

## Domain Storytelling (opcional)

Duas histórias contam, com o vocabulário da linguagem ubíqua, como o sistema funciona nesta fase.
Cada linha é uma frase, lida na ordem dos números: **quem** faz **o quê**, com **qual objeto de
trabalho** e **para quem**. À direita fica a regra de negócio que vale naquela frase. As frases
repetem as regras R1 a R18 e o Event Storming; não criam regra nova.

### 9. Uma pessoa entra na plataforma

![Domain Storytelling: entrada na plataforma](diagramas/09-ds-entrada-na-plataforma.svg)

### 10. Um jogo chega à biblioteca

![Domain Storytelling: do jogo à biblioteca](diagramas/10-ds-do-jogo-a-biblioteca.svg)

## Implementação

| Item | Definição |
|---|---|
| Módulos | Identidade e Acesso, Catálogo e Biblioteca, no mesmo monólito |
| Agregados | `Usuario`, `Jogo`, `Promocao` e `Biblioteca` (uma por usuário) |
| Value Objects | `Email`, `Senha`, `Preco`, `Desconto`, `PeriodoDeVigencia`, `AlvoDaPromocao` |
| Serviço de domínio | `PoliticaDePreco`, que calcula o preço vigente |
| Erros | `Result<T>` com `DomainError`, no lugar de exceções para fluxo de negócio |
| Eventos | Contrato completo (`EventId`, `EventType`, `EventVersion`, `AggregateId`, `AggregateName`, `OccurredAt`, `CorrelationId`, `Payload`) |
| Camadas | Domain sem nenhum pacote; Application depende só do Domain; Infrastructure implementa as portas; testes de arquitetura com ArchUnitNET |
| Persistência | EF Core. A migration `DomainModel` renomeia as tabelas sem apagar dados; a antiga tabela de compras guarda os itens da biblioteca, com índice único por usuário e jogo |
| Senha | Hash na porta `ISenhaHasher`, comparado em tempo constante. O formato não mudou, então as senhas já gravadas continuam valendo |
| TDD | Value Objects e `PoliticaDePreco` |
| BDD | Módulo Biblioteca: os [cenários aprovados](../../../TheThroneOfGames.E2E.Tests/Features/Biblioteca.feature) rodam pela API HTTP, com Reqnroll |

O vocabulário está na [linguagem ubíqua](linguagem-ubiqua.md).

### Camadas do monólito

![Camadas do monólito](diagramas/11-camadas.svg)

## Sobre os diagramas da disciplina

O enunciado pede "diagramas conforme apresentado na disciplina de DDD". **O material da disciplina
não foi fornecido.** Foram usados Event Storming (visão geral, processo e design) e mapa de
contexto, além do Domain Storytelling, que é opcional. Se a disciplina pediu outro formato, ele
precisa ser incluído.

## Como editar

Os quadros são gerados a partir de [`tools/ddd/modelo.py`](../../../tools/ddd/modelo.py):

```powershell
python tools/ddd/gerar_diagramas.py --png
```

O gerador para com erro se um evento ou hotspot dos fluxos faltar na visão geral. O arquivo
[`fcg-fase1.drawio`](diagramas/fcg-fase1.drawio) abre no draw.io, com um quadro por página.
Edições feitas direto nele são sobrescritas na próxima geração.
