# Modelo de domínio: FIAP Cloud Games, Fase 1

> **Situação: proposta aguardando revisão (etapa E3).** A refatoração do código (E4) só começa
> depois dela.

## Como revisar

1. Responda as [duas decisões](#duas-decisões-que-são-suas).
2. Passe os olhos nos [outros oito itens](#oito-itens-que-vou-adotar-salvo-objeção). Só precisa
   responder se discordar de algum.
3. Veja os dois fluxos obrigatórios: [criação de usuários](#2-criação-de-usuários-obrigatório) e
   [criação de jogos](#3-criação-de-jogos-obrigatório).
4. Confira os [cenários da biblioteca](bdd/biblioteca.feature), que serão os critérios de aceite.

"Hoje" descreve o que o sistema fez em testes de 27/11/2026. Os quadros ainda mostram em vermelho
os dez pontos (H1 a H10); depois da sua resposta eles viram regras e saem dos quadros.

## Duas decisões que são suas

### Decisão 1: o que significa excluir um usuário (H1)

**Exemplo:** Maria tem três jogos, e o administrador manda excluir a conta dela.

**Hoje:** não existe a opção de excluir usuário. Se a conta for apagada no banco, os registros dos
jogos adquiridos são apagados junto.

| Opção | O que acontece | Efeito |
|---|---|---|
| **A (recomendada)** | A conta é apenas bloqueada | Maria não entra mais; o histórico fica e a conta pode ser reativada |
| B | A conta e os jogos adquiridos são apagados | Não há como desfazer. Faz sentido se houver obrigação de apagar os dados, como um pedido com base na LGPD |

### Decisão 2: bloquear na hora quem já está logado (H10)

**Exemplo:** João está usando o sistema, e o administrador bloqueia a conta dele ou retira o perfil
de administrador.

**Hoje:** a conta bloqueada continua acessando, e o administrador rebaixado continua abrindo a área
de administração. O acesso só termina quando o login expira, em até duas horas.

| Opção | O que acontece | Efeito |
|---|---|---|
| **A (recomendada)** | O acesso é cortado no próximo clique | O sistema consulta o banco a cada requisição de quem está logado; o teste de carga vai medir o custo |
| B | Continua como hoje | Sem consulta extra; o acesso indevido pode durar até duas horas |

## Oito itens que vou adotar, salvo objeção

| Assunto | Hoje | Como vai ficar | Quadro |
|---|---|---|---|
| Admin cadastra uma pessoa | Não existe | A conta nasce ativa, com o perfil e a senha que o admin definir, na mesma regra de senha | H2 |
| Admin age sobre a própria conta | Consegue se bloquear e se rebaixar | Não consegue, para não se trancar para fora | H3 |
| Preço do jogo | Grava preço negativo (-R$ 0,40) e aceita até R$ 1.000,50 (falha) | De R$ 0,00 a R$ 1.000,00 | H4 |
| Período e centavos da promoção | Não há data de início, e o desconto aceita -40% e 140% (falha) | Vale a partir do início e deixa de valer no instante do fim. Desconto inteiro de 1% a 90%. Meio centavo sobe: R$ 10,50 com 15% = R$ 8,93 | H5 |
| Alterar ou excluir promoção | Altera; excluir apaga o registro | Altera; "excluir" passa a encerrar, sem apagar. Quem já adquiriu mantém o preço pago | H6 |
| Jogos de uma promoção | A lista de jogos é ignorada | Só jogos que existem. Um indisponível pode entrar, e o desconto só aparece se ele voltar | H7 |
| Jogo excluído pode voltar | Volta, inclusive sem querer (falha) | Volta somente por uma ação explícita do admin | H8 |
| Admin adquire jogos | Ninguém consegue adquirir ainda | O admin também pode | H9 |

As três linhas marcadas como **falha** entram na etapa E4, cada uma com um teste antes da correção
(F11 e F12 no [plano](../PLANO-FASE-1.md)).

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

## Proposta de implementação (E4 e E5)

| Item | Proposta |
|---|---|
| Módulos | Identidade e Acesso, Catálogo e Biblioteca, no mesmo monólito |
| Agregados | `Usuario`, `Jogo`, `Promocao` e `Biblioteca` (uma por usuário) |
| Value Objects | `Email`, `Senha`, `Preco`, `Desconto`, `PeriodoDeVigencia` |
| Serviço de domínio | `PoliticaDePreco`, que calcula o preço vigente |
| Erros | `Result<T>` com `DomainError`, no lugar de exceções para fluxo de negócio |
| Eventos | Contrato completo (`EventId`, `EventType`, `EventVersion`, `AggregateId`, `AggregateName`, `OccurredAt`, `CorrelationId`, `Payload`) |
| Camadas | Domain sem nenhum pacote; Application depende só do Domain; Infrastructure implementa as portas; testes de arquitetura com ArchUnitNET |
| Persistência | EF Core com migrations novas. Os itens da biblioteca usam a tabela de compras, com índice único por usuário e jogo; as colunas de pedido e pagamento, sem uso, saem |
| Senha | O hash vai para a porta `ISenhaHasher`. A comparação passa a ser em tempo constante: hoje o código usa `SequenceEqual`, apesar de o comentário dizer o contrário |
| TDD | Value Objects e `PoliticaDePreco` |
| BDD | Módulo Biblioteca, com os [cenários propostos](bdd/biblioteca.feature) |

O vocabulário está na [linguagem ubíqua](linguagem-ubiqua.md).

## Sobre os diagramas da disciplina

O enunciado pede "diagramas conforme apresentado na disciplina de DDD". **O material da disciplina
não foi fornecido.** Foram usados Event Storming (visão geral, processo e design) e mapa de
contexto. Se a disciplina pediu outro formato, ele precisa ser incluído. O Domain Storytelling,
opcional, está previsto na etapa E8.

## Como editar

Os quadros são gerados a partir de [`tools/ddd/modelo.py`](../../../tools/ddd/modelo.py):

```powershell
python tools/ddd/gerar_diagramas.py --png
```

O gerador para com erro se um evento ou hotspot dos fluxos faltar na visão geral. O arquivo
[`fcg-fase1.drawio`](diagramas/fcg-fase1.drawio) abre no draw.io, com um quadro por página.
Edições feitas direto nele são sobrescritas na próxima geração.
