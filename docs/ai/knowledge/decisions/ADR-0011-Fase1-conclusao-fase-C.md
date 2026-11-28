# ADR-0011 — TheThroneOfGames.Monolith — Fase 1, conclusão da Fase C

> **Gerado por:** manualmente, para registrar as decisões. A lista das tarefas está no ADR-0010,
> gerado pelo `tools/reflect.py`.
> **Data:** 2026-11-28
> **Status:** **Accepted** — Fase C aprovada pelo Domain Expert em 2026-11-28.
> **Escopo:** somente a branch `release/fase-1-monolito`.

---

## Contexto

A Fase C do plano (`docs/fase-1/PLANO-FASE-1.md`) prova o uso e a carga (E7) e entrega os
opcionais do enunciado (E8).

## Decisões

1. **Consulta da biblioteca:** porta de leitura própria (`IConsultaDaBiblioteca`), sem passar pelos
   agregados. O padrão é EF Core; `Biblioteca:Consulta=Dapper` troca a implementação. O Dapper
   rendeu cerca de 27% mais no teste isolado, ao custo de SQL mantido à mão, só para SQL Server.
2. **GraphQL:** somente leitura do catálogo, pelo mesmo caso de uso e com o mesmo JWT. A tela e a
   introspecção ficam desligadas fora do desenvolvimento, salvo `GraphQL:Ide=true`.
3. **MongoDB:** cópia de melhor esforço dos eventos de domínio, gravada em segundo plano. O SQL
   Server é a fonte dos dados; eventos na fila se perdem se a API cair. Não é uma outbox.
4. **Licença:** aceita a `ChilliCream.Nitro.App`, que acompanha o HotChocolate sob a ChilliCream
   License 1.0 (uso gratuito, código não aberto).
5. **Carga:** Prometheus e Grafana próprios do teste, sem acesso anônimo.

## Consequências

- Os testes de integração passam a exigir um MongoDB, além do SQL Server.
- Se os eventos precisarem de entrega garantida (fases seguintes), a cópia no MongoDB não serve:
  será preciso uma outbox transacional.
- Não verificados: `docker compose up` do ambiente completo e GitHub Actions.

## Supersede / Relacionados

- Supersede: *(nenhum)*
- Relacionado a: ADR-0009, ADR-0010.
