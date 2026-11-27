# Modelo de domínio: FIAP Cloud Games, Fase 1

> **Situação: proposta aguardando revisão (etapa E3).** A refatoração do código (E4) só começa
> depois dela.

## Como revisar

1. Veja os dois fluxos obrigatórios: [criação de usuários](#2-criação-de-usuários-obrigatório) e
   [criação de jogos](#3-criação-de-jogos-obrigatório).
2. Responda os [10 pontos em aberto](#pontos-em-aberto). Os quadros já desenham a resposta
   recomendada. **"Aprovado" aceita todas as recomendações**, o glossário, os agregados e os
   cenários BDD.
3. Confira os [cenários da biblioteca](bdd/biblioteca.feature), que serão os critérios de aceite.

## Pontos em aberto

Nenhuma das regras R1 a R10 responde estas perguntas.

| # | Pergunta | Recomendação | Consequência ou alternativa |
|---|---|---|---|
| H1 | Excluir um usuário é desativá-lo? | **Sim.** Sem exclusão física no MVP | Apagar o registro hoje apagaria em cascata a biblioteca dele. Excluir de verdade exige regra de retenção ou anonimização |
| H2 | Como nasce a conta criada pelo Admin? | **Ativa**, com o perfil escolhido e senha inicial definida pelo Admin, na mesma política de senha | Alternativa: nascer pendente, com token |
| H3 | O Admin pode rebaixar ou desativar a si mesmo? | **Não.** Quem executa a ação continua administrador | Permitir abre o risco de ficar sem nenhum administrador |
| H4 | O preço continua limitado a 1000? | **Manter.** O limite já existe na validação da API, mas não está nas regras aprovadas | Remover o teto deixa só "preço não negativo" |
| H5 | Como tratar os limites da vigência e o arredondamento? | O **início está incluído e o fim não**, em UTC. Desconto em percentual inteiro. Preço arredondado ao centavo, **meio para cima** (10,50 com 15% = 8,93) | Os descontos gravados hoje como fração serão convertidos para percentual |
| H6 | A promoção pode ser alterada e encerrada? | **Sim.** Preços já pagos não mudam, e "excluir" passa a encerrar | Hoje o `DELETE` apaga o registro |
| H7 | Quais jogos entram em uma promoção? | **Todos precisam existir.** Um indisponível pode entrar, sem efeito enquanto estiver assim | Alternativa: recusar jogos indisponíveis |
| H8 | Um jogo "excluído" pode voltar? | **Sim**, o Admin o disponibiliza de novo | Sem isso, a exclusão vira definitiva |
| H9 | O Admin também adquire jogos? | **Sim.** Ele também é usuário da plataforma | Alternativa: biblioteca só para o perfil Usuário |
| H10 | Desativar a conta derruba um JWT já emitido? | **Sim:** conferir a cada requisição se a conta segue ativa e com o mesmo perfil | Custa uma consulta por requisição autenticada, que o teste de carga vai medir. Sem isso, o acesso dura até 2 h |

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
