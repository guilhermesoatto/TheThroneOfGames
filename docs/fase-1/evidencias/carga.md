# Teste de carga

Gerado por `tools/fase1/carga.js`. Cada perfil sobe a API em Release num banco SQL Server novo, com
100 jogos, 3 promoções e usuários com 5 jogos cada (5 usuários no smoke e 300 nos demais).
A mistura é de 60% catálogo, 20% biblioteca, 10% aquisição, 7% login e 3% cadastro e ativação, com
pausas de 0,5 a 1,5 s.

**Ambiente:** gerador, API e banco na mesma máquina (12 CPUs lógicas, 16 GB). Os números servem para comparar versões, não para estimar a capacidade em
produção. Commit medido: 6734348, 5d90655, be6425a, a74c85f, b904e07, 44d6bd8, 07737d5.

## Resumo por perfil

| Perfil | VUs (máx.) | Pedidos | Falhas | Checks | p95 leitura | p95 aquisição | p95 login | Duplicatas | 5xx | Dentro das metas |
|---|---|---|---|---|---|---|---|---|---|---|
| smoke | 1 | 30 | 0.00% | 100.00% | 42.9 ms | 14.9 ms | 33.7 ms | 0 | 0 | sim |
| smoke (entrega) | 1 | 30 | 0.00% | 100.00% | 62.6 ms | - | 34.0 ms | 0 | 0 | sim |
| carga | 50 | 12291 | 0.00% | 100.00% | 13.1 ms | 16.5 ms | 32.7 ms | 0 | 0 | sim |
| carga (entrega) | 50 | 12249 | 0.00% | 100.00% | 14.0 ms | 19.8 ms | 31.3 ms | 0 | 0 | sim |
| carga (final) | 50 | 12170 | 0.00% | 100.00% | 25.2 ms | 27.6 ms | 32.9 ms | 0 | 0 | sim |
| carga (final-2) | 50 | 12280 | 0.00% | 100.00% | 12.0 ms | 15.7 ms | 31.7 ms | 0 | 0 | sim |
| estresse | 300 | 82837 | 0.00% | 100.00% | 17.4 ms | 22.1 ms | 33.4 ms | 0 | 0 | sim |
| estresse (entrega) | 300 | 82770 | 0.00% | 100.00% | 11.9 ms | 17.8 ms | 31.4 ms | 0 | 0 | sim |
| estresse (final) | 300 | 82501 | 0.00% | 100.00% | 20.3 ms | 24.4 ms | 33.1 ms | 0 | 0 | sim |
| pico | 200 | 9020 | 0.00% | 100.00% | 12.7 ms | 16.4 ms | 32.9 ms | 0 | 0 | sim |
| pico (entrega) | 200 | 9054 | 0.00% | 100.00% | 8.2 ms | 10.5 ms | 31.4 ms | 0 | 0 | sim |
| pico (final) | 200 | 9115 | 0.00% | 100.00% | 9.0 ms | 11.4 ms | 32.0 ms | 0 | 0 | sim |
| demonstracao | 50 | 3471 | 0.00% | 100.00% | 12.1 ms | 16.6 ms | 33.2 ms | 0 | 0 | sim |
| demonstracao (entrega) | 50 | 3485 | 0.00% | 100.00% | 11.5 ms | 17.2 ms | 30.7 ms | 0 | 0 | sim |
| demonstracao (grafana) | 50 | 3489 | 0.00% | 100.00% | 12.1 ms | 17.2 ms | 32.3 ms | 0 | 0 | sim |
| demonstracao (mongo) | 50 | 3485 | 0.00% | 100.00% | 11.8 ms | 19.9 ms | 33.0 ms | 0 | 0 | sim |

Um 409 em uma aquisição repetida é a resposta correta e não conta como falha.

## Tempos por operação

### smoke

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 8.5 ms | 42.9 ms | 102 ms | 122 ms | < 300 ms |
| aquisição | 12.1 ms | 14.9 ms | 15.1 ms | 15.2 ms | < 500 ms |
| login | 33.5 ms | 33.7 ms | 33.7 ms | 33.7 ms | < 800 ms |
| `GET /api/game` | 9.2 ms | 47.1 ms | 107 ms | 122 ms | |
| `GET /api/library` | 7.7 ms | 28.8 ms | 33.0 ms | 34.0 ms | |
| `GET /api/library/available` | 42.1 ms | 42.1 ms | 42.1 ms | 42.1 ms | |

### smoke (entrega)

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 9.6 ms | 62.6 ms | 99.4 ms | 110 ms | < 300 ms |
| login | 31.1 ms | 34.0 ms | 34.3 ms | 34.4 ms | < 800 ms |
| cadastro e ativação | 33.4 ms | 42.2 ms | 43.1 ms | 43.3 ms | sem meta |
| `GET /api/game` | 9.5 ms | 42.2 ms | 96.7 ms | 110 ms | |
| `GET /api/library` | 35.6 ms | 60.4 ms | 62.6 ms | 63.2 ms | |
| `GET /api/library/available` | 59.4 ms | 59.4 ms | 59.4 ms | 59.4 ms | |

### carga

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 5.8 ms | 13.1 ms | 20.7 ms | 111 ms | < 300 ms |
| aquisição | 8.1 ms | 16.5 ms | 26.2 ms | 45.8 ms | < 500 ms |
| login | 29.6 ms | 32.7 ms | 35.0 ms | 38.9 ms | < 800 ms |
| cadastro e ativação | 18.1 ms | 34.4 ms | 37.0 ms | 49.8 ms | sem meta |
| `GET /api/game` | 5.8 ms | 12.9 ms | 20.1 ms | 111 ms | |
| `GET /api/library` | 5.4 ms | 11.3 ms | 15.8 ms | 42.0 ms | |
| `GET /api/library/available` | 8.3 ms | 24.6 ms | 32.5 ms | 60.6 ms | |

### carga (entrega)

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 5.5 ms | 14.0 ms | 21.0 ms | 97.6 ms | < 300 ms |
| aquisição | 7.6 ms | 19.8 ms | 25.1 ms | 30.9 ms | < 500 ms |
| login | 27.9 ms | 31.3 ms | 33.9 ms | 35.1 ms | < 800 ms |
| cadastro e ativação | 17.3 ms | 32.6 ms | 38.5 ms | 65.9 ms | sem meta |
| `GET /api/game` | 5.5 ms | 14.8 ms | 19.7 ms | 45.1 ms | |
| `GET /api/library` | 3.5 ms | 9.4 ms | 11.7 ms | 71.6 ms | |
| `GET /api/library/available` | 7.8 ms | 25.2 ms | 32.3 ms | 97.6 ms | |

### carga (final)

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 13.3 ms | 25.2 ms | 32.5 ms | 87.2 ms | < 300 ms |
| aquisição | 18.4 ms | 27.6 ms | 34.4 ms | 51.5 ms | < 500 ms |
| login | 25.4 ms | 32.9 ms | 36.3 ms | 57.3 ms | < 800 ms |
| cadastro e ativação | 19.2 ms | 36.2 ms | 41.8 ms | 54.7 ms | sem meta |
| `GET /api/game` | 14.8 ms | 22.4 ms | 28.4 ms | 87.2 ms | |
| `GET /api/library` | 9.1 ms | 13.0 ms | 16.3 ms | 62.4 ms | |
| `GET /api/library/available` | 24.1 ms | 35.8 ms | 45.1 ms | 56.8 ms | |

### carga (final-2)

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 5.5 ms | 12.0 ms | 20.0 ms | 96.9 ms | < 300 ms |
| aquisição | 7.4 ms | 15.7 ms | 23.9 ms | 27.9 ms | < 500 ms |
| login | 28.5 ms | 31.7 ms | 34.2 ms | 48.5 ms | < 800 ms |
| cadastro e ativação | 16.7 ms | 32.3 ms | 36.0 ms | 47.6 ms | sem meta |
| `GET /api/game` | 5.6 ms | 12.8 ms | 19.2 ms | 96.9 ms | |
| `GET /api/library` | 3.5 ms | 8.4 ms | 11.4 ms | 72.0 ms | |
| `GET /api/library/available` | 7.8 ms | 24.4 ms | 31.3 ms | 60.9 ms | |

### estresse

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 5.6 ms | 17.4 ms | 27.9 ms | 91.3 ms | < 300 ms |
| aquisição | 7.8 ms | 22.1 ms | 31.5 ms | 54.4 ms | < 500 ms |
| login | 26.5 ms | 33.4 ms | 36.5 ms | 55.8 ms | < 800 ms |
| cadastro e ativação | 17.1 ms | 33.7 ms | 38.8 ms | 66.5 ms | sem meta |
| `GET /api/game` | 5.5 ms | 17.0 ms | 25.4 ms | 91.3 ms | |
| `GET /api/library` | 5.3 ms | 14.1 ms | 20.6 ms | 41.1 ms | |
| `GET /api/library/available` | 8.3 ms | 30.1 ms | 41.7 ms | 60.7 ms | |

### estresse (entrega)

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 4.9 ms | 11.9 ms | 20.8 ms | 86.3 ms | < 300 ms |
| aquisição | 6.8 ms | 17.8 ms | 25.6 ms | 73.8 ms | < 500 ms |
| login | 26.0 ms | 31.4 ms | 34.7 ms | 44.7 ms | < 800 ms |
| cadastro e ativação | 15.6 ms | 32.0 ms | 38.0 ms | 60.1 ms | sem meta |
| `GET /api/game` | 5.0 ms | 12.3 ms | 19.6 ms | 86.3 ms | |
| `GET /api/library` | 3.1 ms | 8.0 ms | 12.0 ms | 55.1 ms | |
| `GET /api/library/available` | 7.2 ms | 22.7 ms | 36.0 ms | 74.1 ms | |

### estresse (final)

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 5.6 ms | 20.3 ms | 28.7 ms | 76.9 ms | < 300 ms |
| aquisição | 9.5 ms | 24.4 ms | 31.6 ms | 61.7 ms | < 500 ms |
| login | 24.6 ms | 33.1 ms | 37.6 ms | 45.6 ms | < 800 ms |
| cadastro e ativação | 16.2 ms | 33.4 ms | 39.5 ms | 54.3 ms | sem meta |
| `GET /api/game` | 5.6 ms | 19.4 ms | 25.4 ms | 55.3 ms | |
| `GET /api/library` | 3.5 ms | 11.7 ms | 16.0 ms | 75.4 ms | |
| `GET /api/library/available` | 10.8 ms | 31.7 ms | 41.7 ms | 76.9 ms | |

### pico

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 5.4 ms | 12.7 ms | 21.5 ms | 102 ms | < 300 ms |
| aquisição | 6.9 ms | 16.4 ms | 22.3 ms | 55.7 ms | < 500 ms |
| login | 28.3 ms | 32.9 ms | 35.7 ms | 37.5 ms | < 800 ms |
| cadastro e ativação | 16.3 ms | 34.1 ms | 38.9 ms | 61.7 ms | sem meta |
| `GET /api/game` | 5.5 ms | 13.2 ms | 21.2 ms | 102 ms | |
| `GET /api/library` | 4.0 ms | 9.1 ms | 13.4 ms | 69.5 ms | |
| `GET /api/library/available` | 6.9 ms | 19.6 ms | 27.3 ms | 62.8 ms | |

### pico (entrega)

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 4.9 ms | 8.2 ms | 13.9 ms | 70.6 ms | < 300 ms |
| aquisição | 6.3 ms | 10.5 ms | 17.3 ms | 26.2 ms | < 500 ms |
| login | 26.9 ms | 31.4 ms | 35.7 ms | 42.8 ms | < 800 ms |
| cadastro e ativação | 16.0 ms | 32.6 ms | 36.4 ms | 56.8 ms | sem meta |
| `GET /api/game` | 5.0 ms | 8.2 ms | 14.4 ms | 70.6 ms | |
| `GET /api/library` | 3.0 ms | 5.6 ms | 8.1 ms | 60.1 ms | |
| `GET /api/library/available` | 6.4 ms | 10.6 ms | 24.8 ms | 52.9 ms | |

### pico (final)

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 5.0 ms | 9.0 ms | 15.9 ms | 90.4 ms | < 300 ms |
| aquisição | 6.3 ms | 11.4 ms | 22.8 ms | 45.6 ms | < 500 ms |
| login | 26.6 ms | 32.0 ms | 36.2 ms | 48.1 ms | < 800 ms |
| cadastro e ativação | 15.7 ms | 31.6 ms | 35.1 ms | 53.0 ms | sem meta |
| `GET /api/game` | 5.1 ms | 9.1 ms | 15.6 ms | 90.4 ms | |
| `GET /api/library` | 3.0 ms | 5.5 ms | 9.7 ms | 68.9 ms | |
| `GET /api/library/available` | 6.4 ms | 12.9 ms | 25.7 ms | 59.9 ms | |

### demonstracao

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 5.7 ms | 12.1 ms | 23.7 ms | 95.0 ms | < 300 ms |
| aquisição | 7.5 ms | 16.6 ms | 27.7 ms | 98.2 ms | < 500 ms |
| login | 29.6 ms | 33.2 ms | 36.0 ms | 53.0 ms | < 800 ms |
| cadastro e ativação | 18.9 ms | 33.6 ms | 40.3 ms | 55.5 ms | sem meta |
| `GET /api/game` | 5.8 ms | 12.1 ms | 23.2 ms | 95.0 ms | |
| `GET /api/library` | 4.4 ms | 8.2 ms | 13.5 ms | 37.0 ms | |
| `GET /api/library/available` | 7.6 ms | 19.8 ms | 27.6 ms | 61.5 ms | |

### demonstracao (entrega)

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 5.5 ms | 11.5 ms | 20.0 ms | 56.9 ms | < 300 ms |
| aquisição | 6.9 ms | 17.2 ms | 24.4 ms | 28.9 ms | < 500 ms |
| login | 27.7 ms | 30.7 ms | 32.0 ms | 33.3 ms | < 800 ms |
| cadastro e ativação | 17.7 ms | 32.4 ms | 36.8 ms | 55.2 ms | sem meta |
| `GET /api/game` | 5.5 ms | 12.0 ms | 18.8 ms | 56.9 ms | |
| `GET /api/library` | 3.4 ms | 9.1 ms | 10.8 ms | 42.7 ms | |
| `GET /api/library/available` | 7.0 ms | 22.2 ms | 29.1 ms | 49.0 ms | |

### demonstracao (grafana)

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 6.0 ms | 12.1 ms | 24.0 ms | 122 ms | < 300 ms |
| aquisição | 7.7 ms | 17.2 ms | 29.0 ms | 34.3 ms | < 500 ms |
| login | 29.0 ms | 32.3 ms | 36.1 ms | 39.6 ms | < 800 ms |
| cadastro e ativação | 18.9 ms | 34.6 ms | 52.9 ms | 61.6 ms | sem meta |
| `GET /api/game` | 6.0 ms | 12.1 ms | 22.9 ms | 122 ms | |
| `GET /api/library` | 4.5 ms | 10.0 ms | 15.2 ms | 31.6 ms | |
| `GET /api/library/available` | 7.6 ms | 24.8 ms | 30.4 ms | 58.8 ms | |

### demonstracao (mongo)

| Operação | Mediana | p95 | p99 | Máximo | Meta de p95 |
|---|---|---|---|---|---|
| leitura | 5.6 ms | 11.8 ms | 22.4 ms | 76.9 ms | < 300 ms |
| aquisição | 7.3 ms | 19.9 ms | 31.5 ms | 47.0 ms | < 500 ms |
| login | 29.5 ms | 33.0 ms | 34.7 ms | 37.7 ms | < 800 ms |
| cadastro e ativação | 18.8 ms | 34.8 ms | 45.0 ms | 51.2 ms | sem meta |
| `GET /api/game` | 5.7 ms | 13.4 ms | 21.2 ms | 76.9 ms | |
| `GET /api/library` | 3.5 ms | 7.9 ms | 11.9 ms | 70.7 ms | |
| `GET /api/library/available` | 7.2 ms | 21.7 ms | 34.7 ms | 56.1 ms | |

## Disputa pela mesma aquisição

10 rodadas com 20 pedidos simultâneos do mesmo usuário para o mesmo jogo.

- Checks: 100.00% (em cada rodada, exatamente uma aquisição e 19 respostas 409)
- Itens de biblioteca gravados: 10
- Duplicatas no banco: 0
- Respostas 5xx: 0

## Disputa pela mesma aquisição (entrega)

10 rodadas com 20 pedidos simultâneos do mesmo usuário para o mesmo jogo.

- Checks: 100.00% (em cada rodada, exatamente uma aquisição e 19 respostas 409)
- Itens de biblioteca gravados: 10
- Duplicatas no banco: 0
- Respostas 5xx: 0

## Consulta da biblioteca

Somente `GET /api/library`, com 20 usuários virtuais sem pausa por 60 s e bibliotecas de 50 jogos.

| Versão | Commit | Pedidos por segundo | Mediana | p95 | p99 | Falhas |
|---|---|---|---|---|---|---|
| antes | 6734348 | 1775 | 9.9 ms | 19.7 ms | 25.5 ms | 0.00% |
| dapper | 5d90655 | 3041 | 5.8 ms | 10.8 ms | 14.5 ms | 0.00% |
| dapper-2 | 5d90655 | 3212 | 5.6 ms | 10.2 ms | 13.4 ms | 0.00% |
| ef | 5d90655 | 2578 | 6.9 ms | 13.0 ms | 18.0 ms | 0.00% |
| ef-2 | 5d90655 | 2346 | 7.7 ms | 14.0 ms | 20.0 ms | 0.00% |
