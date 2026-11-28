# Simulação de uso pelo Swagger

Gerado por `tools/fase1/uso-swagger.js` em 28/11/2026, 01:05:12.
A API roda em Release, com SQL Server num banco descartável. Cada passo usa o **Try it out** do Swagger UI.

**15 de 15 passos conforme o esperado**, em 55 s.

| # | Ação | Esperado | Observado | Resultado |
|---|---|---|---|---|
| 1 | Cadastro com e-mail inválido | 400 | 400: E-mail inválido. | OK |
| 2 | Cadastro com senha fraca | 400 | 400: A senha precisa de uma letra e um caractere especial. | OK |
| 3 | Cadastro tentando enviar o perfil Admin | conta criada como User | conta criada como User; o campo role foi ignorado | OK |
| 4 | Cadastro válido | 200 com o token de ativação | 200; a conta fica pendente até a ativação | OK |
| 5 | Mesmo e-mail de novo, em maiúsculas | 409 | 409: E-mail já cadastrado. | OK |
| 6 | Login antes de ativar | 401 | 401: Credenciais inválidas ou conta não ativada. | OK |
| 7 | Ativar a conta e reutilizar o token | 200 e depois 400 | 200 na primeira vez e 400 na segunda | OK |
| 8 | Login e Authorize | 200 com JWT | 200 com JWT, perfil User | OK |
| 9 | Rota de administrador sem token e com perfil User | 401 e 403 | 401 sem token e 403 com o token de um usuário comum | OK |
| 10 | Admin cadastra um jogo e tenta um preço negativo | 201 e 400 | 201 no jogo de R$ 199,90 e 400 no preço negativo: O preço não pode ser negativo. | OK |
| 11 | Admin cria uma promoção por categoria | 201 | 201; 20% em todos os jogos de RPG, já vigente | OK |
| 12 | Usuária vê o preço promocional, adquire e tenta de novo | 201 e 409 | de R$ 199,90 por R$ 159,92; 201 na aquisição e 409 na repetição (biblioteca.jogo_ja_adquirido) | OK |
| 13 | Usuária consulta a biblioteca | 200 com o jogo | 200; um jogo, com o preço pago de R$ 159,92 | OK |
| 14 | Admin desativa a usuária, que tenta entrar e se reativar | 401 no login e 400 na reativação | 401 no login e 400 na tentativa de reativação | OK |
| 15 | Localizar no log o correlation id de uma resposta de erro | log correspondente | o log tem a requisição 5fd9537e-de61-46ac-b254-e9cfe5a29825, com status 409 e o ID de quem pediu | OK |

## Registro do passo 15 no log

```json
{
  "@t": "2026-11-28T04:05:04.1283185Z",
  "RequestMethod": "POST",
  "StatusCode": 409,
  "CorrelationId": "5fd9537e-de61-46ac-b254-e9cfe5a29825",
  "TraceId": "ef2717e8ec2ec68a4ae7982bbc2299a1",
  "UserId": "b3ffb118-e2e3-4948-82cc-fcf9302b61da"
}
```
