# ADR-0007 — TheThroneOfGames.Monolith — Fase 1, conclusão da Fase A

> **Gerado por:** manualmente. `tools/reflect.py` não aceita a fase `0-prerequisites`.
> **Data:** 2026-11-27
> **Status:** **Accepted** — Fase A aprovada pelo Domain Expert em 2026-11-27.
> **Escopo:** somente a branch `release/fase-1-monolito`.

---

## Contexto

A Fase A do plano (`docs/fase-1/PLANO-FASE-1.md`) prepara a base antes da refatoração DDD:
governança, limpeza, segurança e correção de falhas.

## Decisões

1. **Perfil de acesso:** o cadastro público sempre cria `User`. O primeiro Admin vem de
   `Seed:Admin:*`; uma conta comum com o mesmo e-mail nunca é promovida automaticamente (R1).
2. **E-mail:** gravado e consultado na forma normalizada, com índice único (R2).
3. **Ativação:** token de uso único; desativar a conta invalida um token pendente (R9).
4. **Exclusão de jogo:** vira indisponibilidade; a FK da compra para o jogo é `Restrict` (R5).
5. **Erros 500:** respondem `problem+json` com `traceId` e `correlationId`, sem detalhe interno.
6. **Segredos:** fora do repositório (user-secrets ou `.env`); a API não sobe sem chave JWT válida.
7. **CI da Fase 1:** build, lint, testes e segurança; sem publicação de imagem.
8. **Dependência:** `System.Security.Cryptography.Pkcs` fixado em 10.0.15 até o `SqlClient`
   trazer 10.0.13 ou superior.

## Consequências

- Mudanças de contrato: a rota `/api/usuario/register` deixou de existir e o campo `role` saiu do
  cadastro. `DELETE /api/admin/game/{id}` não apaga mais o registro.
- Três migrations novas; a de e-mail único falha em um banco com e-mails repetidos.
- Pendências transferidas para a Fase B: token de ativação na resposta somente por configuração
  (R10) e validade de um JWT já emitido após a desativação da conta.

## Supersede / Relacionados

- Supersede: *(nenhum)*
- Relacionado a: ADR-0005, ADR-0006.
