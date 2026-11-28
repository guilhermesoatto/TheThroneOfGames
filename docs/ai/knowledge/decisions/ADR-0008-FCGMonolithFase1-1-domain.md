# ADR-0008: FCGMonolithFase1 — Domain Layer

**Status:** Accepted
**Date:** 2026-11-28
**Aggregate:** FCGMonolithFase1
**Bounded Context:** platform
**Phase:** 1-domain

---

## Context

Phase `1-domain` of aggregate `FCGMonolithFase1` was completed and approved by the Domain Expert.
This ADR captures the decisions made during the Domain Layer implementation.

## Decisions Made

- **Event Storming (criação de usuários e de jogos, aquisição e promoção) e linguagem ubíqua. Revisão do Domain Expert antes da refatoração.**
  - Test: `revisão manual do Domain Expert`
- **Refatoração DDD: Value Objects, agregados Usuario, Jogo, Promocao e Biblioteca, Result<T>, eventos de domínio, Domain sem NuGet e testes de arquitetura. Corrige também F11 (preço e desconto fora da faixa) e F12 (atualização reativa jogo excluído).**
  - Test: `dotnet test TheThroneOfGames.sln`

## Artifacts Produced

- `docs/fase-1/ddd`
- `tools/ddd`
- `TheThroneOfGames.Domain`
- `TheThroneOfGames.Application`
- `TheThroneOfGames.Infrastructure`
- `TheThroneOfGames.API`
- `TheThroneOfGames.Architecture.Tests`

## Acceptance Criteria (from prd.json)

- *(criteria not defined for this phase)*

## Consequences

- The `FCGMonolithFase1` aggregate now has a complete Domain Layer implementation.
- Subsequent phases must not violate the layer boundaries established here.
- This ADR is embedded in the `decision-log` ChromaDB collection for semantic retrieval.