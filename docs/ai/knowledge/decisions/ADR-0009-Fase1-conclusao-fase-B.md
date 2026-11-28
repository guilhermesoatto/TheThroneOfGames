# ADR-0009 — TheThroneOfGames.Monolith — Fase 1, conclusão da Fase B

> **Gerado por:** manualmente. `tools/reflect.py` não aceita a fase `2-application`, das etapas
> E5 e E6. A fase `1-domain` (E3 e E4) está no ADR-0008, gerado pela ferramenta.
> **Data:** 2026-11-27
> **Status:** **Accepted** — Fase B aprovada pelo Domain Expert em 2026-11-27.
> **Escopo:** somente a branch `release/fase-1-monolito`.

---

## Contexto

A Fase B do plano (`docs/fase-1/PLANO-FASE-1.md`) modela o domínio (E3 e E4) e entrega as
funcionalidades e a qualidade da API (E5 e E6).

## Decisões

1. **Biblioteca na API:** aquisição pelo preço vigente, sem pagamento (R3); consulta dos próprios
   jogos e dos que ainda podem ser adquiridos. O perfil de quem compra é lido do usuário gravado,
   não do JWT (R18).
2. **Catálogo:** paginado no banco, com até 100 itens por página, filtros e preço vigente.
3. **BDD:** os cenários da Biblioteca rodam pela API HTTP, com Reqnroll.
4. **Erros:** todos em `problem+json` com `correlationId` e `traceId`; as recusas de negócio e os
   conflitos de gravação levam também um `code`.
5. **Log sem dados pessoais (F14):** o EF não registra as exceções de gravação recusada
   (`SaveChangesFailed` e `CommandError`), e o aviso de conflito leva só a mensagem do domínio. A
   mensagem do SQL Server repete o valor duplicado. Uma falha inesperada continua registrada por
   inteiro pelo `ExceptionMiddleware`.
6. **Log fiel (F15):** o resumo da requisição envolve o tratamento de exceções.
7. **Token de ativação (R10):** só volta na resposta com `Activation:ExposeTokenInResponse`.
8. **Swagger:** ligado em desenvolvimento ou com `Swagger:Enabled`; cadeado só nas rotas
   protegidas; exemplos de demonstração que fazem o primeiro acesso funcionar sem digitação.

## Consequências

- Mudanças de contrato: `GET /api/game` devolve uma página; surgem as rotas `/api/library` e as de
  cadastro, edição e exclusão em `/api/admin/user-management`.
- Quem consultar o log não verá o detalhe do banco em um conflito esperado.
- A medição de antes e depois de F8 e a comparação com Dapper ficam para a Fase C.
- Não verificados na Fase B: imagem Docker, `docker compose up`, painel no Grafana e GitHub Actions.

## Supersede / Relacionados

- Supersede: *(nenhum)*
- Relacionado a: ADR-0006, ADR-0007, ADR-0008.
