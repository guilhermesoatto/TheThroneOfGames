# Linguagem ubíqua: Fase 1

> **Situação:** proposta, em revisão junto com o [Event Storming](README.md).
> Vale para o monólito desta branch. O glossário em `docs/ai/knowledge/business-rules/` descreve
> os microsserviços das fases seguintes; `Pedido`, por exemplo, não existe na Fase 1.

Os mesmos termos devem aparecer nos quadros, no código, nos testes e na API.

## Identidade e Acesso

| Termo | Significado | No código | Evitar |
|---|---|---|---|
| Visitante | Pessoa sem sessão, que pode se pré-cadastrar | (não é uma entidade) | |
| Usuário | Pessoa com conta; acessa a plataforma e a própria biblioteca | `Usuario` | User, Cliente, `UserEntity` |
| Administrador | Usuário que cadastra jogos, administra usuários e cria promoções | perfil `Administrador` (gravado como `Admin`) | Root, superusuário |
| Perfil de acesso | Nível de permissão: Usuário ou Administrador | `PerfilDeAcesso` | Role (só no JWT) |
| Pré-cadastro | Criação de uma conta pendente pelo próprio visitante | `PreCadastrar` | Registro |
| Token de ativação | Segredo de uso único que ativa a conta pendente | `TokenDeAtivacao` | Código |
| Situação da conta | Pendente, Ativa ou Desativada | `SituacaoDaConta` | Flag, status |
| Desativar e reativar | Bloquear e liberar o acesso; só o Administrador reativa | `Desativar`, `Reativar` | Excluir, banir |

## Catálogo

| Termo | Significado | No código | Evitar |
|---|---|---|---|
| Jogo | Título oferecido na plataforma | `Jogo` | Game, Produto, `GameEntity` |
| Catálogo | Jogos disponíveis, como o usuário os vê | consulta do módulo Catálogo | Loja, estoque |
| Indisponibilizar | Tirar um jogo do catálogo sem apagar. É o "excluir" do Administrador | `Indisponibilizar` | Deletar, remover |
| Preço | Valor em reais, nunca negativo | `Preco` | Valor |
| Promoção | Desconto percentual, com vigência, para um conjunto de jogos | `Promocao` | Cupom, oferta |
| Desconto | Percentual abatido do preço | `Desconto` | Fração |
| Período de vigência | Intervalo em que a promoção vale | `PeriodoDeVigencia` | Validade |
| Preço vigente | Preço do jogo, já com o maior desconto ativo no instante | `PoliticaDePreco.PrecoVigente` | Preço final |

## Biblioteca

| Termo | Significado | No código | Evitar |
|---|---|---|---|
| Aquisição | Ato de o usuário obter um jogo. Imediata e sem pagamento | `Adquirir`, `JogoAdquirido` | Compra, Pedido, Order |
| Biblioteca | Os jogos que um usuário adquiriu | `Biblioteca` | Inventário, carrinho |
| Item da biblioteca | Um jogo adquirido, com preço pago e data | `ItemDaBiblioteca` | `PurchaseEntity` |
| Preço pago | Preço vigente no momento da aquisição; não muda depois | `PrecoPago` | `TotalPrice` |
