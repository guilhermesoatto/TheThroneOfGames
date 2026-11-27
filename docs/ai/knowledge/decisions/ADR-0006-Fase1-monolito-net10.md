# ADR-0006 — TheThroneOfGames.Monolith — Fase 1 sobre .NET 10

> **Gerado por:** manualmente (não via `tools/reflect.py`): decisão de plataforma e escopo.
> **Data:** 2026-11-27
> **Status:** **Accepted** — decidida pelo Domain Expert em 2026-11-27.
> **Escopo:** somente a branch `release/fase-1-monolito`.

---

## Contexto

O enunciado do Tech Challenge, Fase 1, pede uma **API REST em .NET 8**, monolítica, para usuários e
biblioteca de jogos adquiridos. A base de código disponível (`release/fase-2-monolito`) já está em
.NET 10 (ADR-0005).

O .NET 8 [saiu de suporte em 2026-11-10](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/)
e não recebe mais correções de segurança.

### Alternativas consideradas

| Alternativa | A favor | Contra |
|---|---|---|
| Voltar para .NET 8 | Segue o texto do enunciado | Plataforma sem suporte; retrabalho em pacotes, imagens e CI; SDK/runtime 8 não instalados |
| **Manter .NET 10 (LTS)** | Plataforma com suporte; base já validada com 57 testes | Diverge do texto do enunciado |

## Decisão

1. A entrega da Fase 1 usa **.NET 10**, partindo de `release/fase-2-monolito`.
2. A divergência é declarada no `README.md` e no vídeo, com a justificativa acima.
3. Valem para esta branch as mesmas delimitações da ADR-0005: o monólito `TheThroneOfGames.*` é o
   código em escopo; SQL Server é o banco; testes unitários seguem em MSTest + Moq e os de
   E2E/integração em xUnit. ADR-001..003 continuam valendo para os microsserviços `GameStore.*`.

## Consequências

### Positivas

- Correções de segurança continuam disponíveis.
- Nenhum esforço gasto em regredir a plataforma; o prazo vai para os requisitos funcionais e de DDD.

### Negativas / Trade-offs

- **Risco de avaliação:** o enunciado cita .NET 8. Mitigação: confirmar com o professor no Discord
  antes da entrega.

## Supersede / Relacionados

- Supersede: *(nenhum)*
- Relacionado a: ADR-0005 (migração do monólito para .NET 10).
