# [REPO FAST CONTEXT] — TheThroneOfGames (FIAP Cloud Games)

> Leia este arquivo como **primeira ação** de qualquer sessão antes de consultar outros docs.
> Atualizado manualmente. Execute `python tools/reflect.py` para regenerar automaticamente.

---

## Estado do Sistema (branch `release/fase-1-monolito`)

```
Última atualização: 2026-11-29 (aprovação da Fase D)
Entrega:  Tech Challenge Fase 1 — monólito para usuários e biblioteca de jogos adquiridos
Runtime:  .NET 10 / C# 14 (ADR-006) — SDK em global.json (10.0.302, rollForward latestFeature)
Banco:    SQL Server (EF Core 10) / EF Core InMemory em testes rápidos
Testes:   MSTest + Moq (unitários) + xUnit + WebApplicationFactory (E2E e integração SQL e MongoDB) + Reqnroll (BDD)
Opcionais: Dapper (Biblioteca:Consulta), GraphQL (/graphql), MongoDB (eventos, Mongo:ConnectionString)
Auth:     JWT Bearer
Logs:     Serilog (JSON) + correlation id | Métricas: prometheus-net | Tracing: OpenTelemetry
```

- **PRD ativo:** `docs/ai/tasks/prd-fase1.json`
- **Plano aprovado:** `docs/fase-1/PLANO-FASE-1.md`
- **Fase A do plano:** concluída e **aprovada** em 2026-11-27 (ADR-007)
- **Fase B do plano:** concluída e **aprovada** em 2026-11-27 (ADR-008 e ADR-009). 249 testes passam
- **Fase C do plano:** concluída e **aprovada** em 2026-11-28 (ADR-010 e ADR-011). 273 testes passam
- **Fase D do plano:** concluída e **aprovada** em 2026-11-29 (ADR-012). **O plano não tem mais fases**
- **GitHub:** branch enviada em 2026-11-29, a pedido; os 8 jobs da CI passaram no commit `ed081ae`. Novos envios continuam **só a pedido do Domain Expert**
- **Pendente para a entrega:** link do vídeo e PDF final (`node generate-relatorio.js --phase=1`, em `tools/`, com o link em `tools/fase1/entrega.json`). `docker compose` completo não verificado
- **Uso e carga:** `tools/fase1/` (Swagger com Playwright; k6 e Grafana); resultados em `docs/fase-1/evidencias/`
- **Vídeo:** `node fase1/video/gravar.js [--com-docker]`, dentro de `tools/`; roteiro em `docs/fase-1/video/ROTEIRO.md`. O MP4 fica em `docs/videos/`, fora do Git
- **Migrations:** 7. A última, `DomainModel`, foi **escrita à mão**; um teste compara o esquema com o do modelo
- **Camadas:** API -> Infrastructure -> Application -> Domain (testado em `TheThroneOfGames.Architecture.Tests`)

---

## Escopo desta branch

- Código: `TheThroneOfGames.Domain`, `.Application`, `.Infrastructure`, `.API` e os projetos de teste.
- Os microsserviços `GameStore.*`, PostgreSQL e Kubernetes pertencem às branches das Fases 3 e 4
  e **não existem aqui**.
- Nesta branch o namespace `TheThroneOfGames.*` é o código em uso (ADR-005 e ADR-006).

## Agregados

| Agregado | Pasta no Domain | Observação |
|---|---|---|
| `Usuario` | `Identidade/` | VOs `Email` e `Senha` |
| `Jogo` | `Catalogo/` | VO `Preco` |
| `Promocao` | `Catalogo/` | VOs `Desconto`, `PeriodoDeVigencia`, `AlvoDaPromocao`; serviço `PoliticaDePreco` |
| `Biblioteca` | `Bibliotecas/` | `/api/library`; BDD em `TheThroneOfGames.E2E.Tests/Features/` |

---

## Regras de negócio aprovadas

R1 a R18, em `docs/ai/tasks/prd-fase1.json` (`businessRules`). Modelo em `docs/fase-1/ddd/`.

---

## ADRs Registrados

| ID | Decisão | Data |
|---|---|---|
| ADR-001 | Migração de SQL Server para PostgreSQL 16 Alpine (microsserviços) | 2026-01-15 |
| ADR-002 | Adoção de Bounded Contexts (DDD) — saída de arquitetura monolítica (microsserviços) | 2026-01-10 |
| ADR-003 | Testes migrados para xUnit+FluentAssertions+NSubstitute (microsserviços) | 2026-05-26 |
| ADR-004 | Aplicação do suitcase ia-arquiteto-hexagon-pattern (dotnet stack) | 2026-05-26 |
| ADR-005 | Monólito Fase 2: `net10.0`, CI/CD em jobs separados, suíte E2E e integração SQL, job de segurança | 2026-09-06 |
| ADR-006 | Entrega da Fase 1 sobre .NET 10, apesar de o enunciado citar .NET 8 | 2026-11-27 |
| ADR-007 | Conclusão da Fase A: segurança, integridade, segredos e CI da Fase 1 | 2026-11-27 |
| ADR-008 | Fase B, domínio: Event Storming e refatoração DDD (gerado pelo `reflect.py`) | 2026-11-27 |
| ADR-009 | Conclusão da Fase B: biblioteca, qualidade da API e log sem dados pessoais | 2026-11-27 |
| ADR-010 | Fase C, adaptadores (gerado pelo `reflect.py`) | 2026-11-28 |
| ADR-011 | Conclusão da Fase C: uso, carga e opcionais | 2026-11-28 |
| ADR-012 | Conclusão da Fase D: documentação, vídeo e relatório | 2026-11-29 |

> Textos completos de ADR-005 a ADR-012 em [`decisions/`](decisions/).
