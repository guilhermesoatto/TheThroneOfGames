# MongoDB: cópia dos eventos de domínio

O SQL Server, com EF Core, é a fonte dos dados. O MongoDB guarda uma cópia dos eventos de domínio,
para consultar o histórico de um agregado. A gravação acontece em segundo plano: a requisição não
espera pelo MongoDB, e uma falha dele vira um aviso no log. O evento também está no log
estruturado. É uma cópia de melhor esforço: eventos que estavam na fila quando a API caiu não são
regravados.

Ligada por `Mongo:ConnectionString`. O banco padrão é `fcg` (`Mongo:Database`).

## Estrutura

Banco `fcg`, coleção `eventos_de_dominio`, um documento por evento.

| Campo | Tipo | Conteúdo |
|---|---|---|
| `_id` | texto (GUID) | `eventId` |
| `eventType` | texto | Nome do evento, como `JogoAdquirido` |
| `eventVersion` | inteiro | Versão do contrato |
| `aggregateName` | texto | `Usuario`, `Jogo`, `Promocao` ou `Biblioteca` |
| `aggregateId` | texto (GUID) | Agregado que gerou o evento |
| `occurredAt` | data (UTC) | Quando aconteceu |
| `correlationId` | texto | Requisição de origem, o mesmo ID do log |
| `payload` | documento | Dados do evento, **sem dados pessoais** |

Índices: `_id`, `{ aggregateId: 1, occurredAt: 1 }` (histórico de um agregado) e `{ eventType: 1 }`.

## Documentos de uma execução

```json
{
  "_id": "c2b6e36c-b0bf-4726-b488-40003c7525a8",
  "eventType": "JogoAdquirido",
  "eventVersion": 1,
  "aggregateName": "Biblioteca",
  "aggregateId": "39ad428d-0ba4-46cc-970b-2f45abf4af38",
  "occurredAt": { "$date": "2026-11-28T04:05:27.596Z" },
  "correlationId": "e11123dc-71b6-4240-9dc0-4adae44cac8a",
  "payload": {
    "jogoId": "5031eda2-45b3-475b-ae5f-97b3b4733cad",
    "precoPago": { "$numberDecimal": "230.90" },
    "promocaoId": ""
  }
}
```

```json
{
  "_id": "8e61e67e-0b31-47be-946d-458e0288a12d",
  "eventType": "UsuarioCadastradoPeloAdmin",
  "eventVersion": 1,
  "aggregateName": "Usuario",
  "aggregateId": "11a60848-e77d-4386-b84e-96853c219963",
  "occurredAt": { "$date": "2026-11-28T04:05:25.850Z" },
  "correlationId": "5e1f05d2-e379-4f5b-a57e-6e0b5dcd1739",
  "payload": { "perfil": "User" }
}
```

`promocaoId` vazio significa que a aquisição foi feita sem promoção.

## Conferência sob carga

Perfil de demonstração (até 50 usuários virtuais), com o MongoDB ligado, em 28/11/2026:

| Conferência | Resultado |
|---|---|
| Itens de biblioteca no SQL Server | 1.793 |
| Eventos `JogoAdquirido` no MongoDB | 1.793 |
| Outros eventos | 556 `AcessoConcedido`, 300 `UsuarioCadastradoPeloAdmin`, 100 `UsuarioPreCadastrado`, 100 `UsuarioAtivado`, 100 `JogoCadastrado`, 3 `PromocaoCriada`, 1 `AdministradorInicialCriado` |
| Documentos com e-mail | 0 |

## Como consultar

Com o `docker compose` no ar (a senha é a de `MONGO_PASSWORD`, no `.env`):

```powershell
docker exec -it thethroneofgames-mongo mongosh -u fcg --authenticationDatabase admin fcg --eval "db.eventos_de_dominio.find().sort({occurredAt:-1}).limit(5)"
```
