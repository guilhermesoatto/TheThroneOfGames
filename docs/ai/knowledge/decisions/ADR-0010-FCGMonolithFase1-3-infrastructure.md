# ADR-0010: FCGMonolithFase1 — Infrastructure Layer (Adapters)

**Status:** Accepted
**Date:** 2026-11-28
**Aggregate:** FCGMonolithFase1
**Bounded Context:** platform
**Phase:** 3-infrastructure

---

## Context

Phase `3-infrastructure` of aggregate `FCGMonolithFase1` was completed and approved by the Domain Expert.
This ADR captures the decisions made during the Infrastructure Layer (Adapters) implementation.

## Decisions Made

- **Roteiro de uso pelo Swagger (Playwright) e teste de carga com k6, com linha de base.**
  - Test: `cd tools && node fase1/uso-swagger.js && node fase1/carga.js todos`
- **Opcionais: Dapper, GraphQL, MongoDB como registro de eventos e Domain Storytelling; carga comparativa.**
  - Test: `dotnet test TheThroneOfGames.sln`

## Artifacts Produced

- `tools`
- `docs/fase-1/evidencias`
- `TheThroneOfGames.Infrastructure`
- `docs/fase-1/ddd`

## Acceptance Criteria (from prd.json)

- *(criteria not defined for this phase)*

## Consequences

- The `FCGMonolithFase1` aggregate now has a complete Infrastructure Layer (Adapters) implementation.
- Subsequent phases must not violate the layer boundaries established here.
- This ADR is embedded in the `decision-log` ChromaDB collection for semantic retrieval.