# language: pt
# Aprovado pelo Domain Expert em 27/11/2026. Executados com Reqnroll contra a API em memória
# (passos em Steps/BibliotecaSteps.cs).
# Regras cobertas: R3, R4, R5, R6, R7, R15 e R18.

Funcionalidade: Biblioteca de jogos adquiridos
  Como usuário da FIAP Cloud Games
  Quero adquirir jogos e consultar a minha biblioteca
  Para ter acesso aos jogos que são meus

  Contexto:
    Dado um usuário com a conta ativa
    E o jogo "Cavaleiros do Código" disponível no catálogo por 100,00

  Cenário: Adquirir um jogo sem promoção
    Quando o usuário adquire o jogo "Cavaleiros do Código"
    Então o jogo aparece na biblioteca com o preço pago de 100,00
    E o evento "JogoAdquirido" é registrado

  Cenário: A promoção vigente reduz o preço pago
    Dado uma promoção vigente de 20% para o jogo "Cavaleiros do Código"
    Quando o usuário adquire o jogo "Cavaleiros do Código"
    Então o jogo aparece na biblioteca com o preço pago de 80,00

  Cenário: Promoção por categoria vale também para jogos cadastrados depois
    Dado uma promoção vigente de 25% para a categoria "RPG"
    E depois disso o jogo "Masmorra" de categoria "rpg" é cadastrado por 40,00
    Quando o usuário adquire o jogo "Masmorra"
    Então o jogo aparece na biblioteca com o preço pago de 30,00

  Cenário: Promoção por fornecedor ignora maiúsculas e espaços
    Dado o jogo "Nave Estelar" do fornecedor "Estúdio Aurora" disponível no catálogo por 50,00
    E uma promoção vigente de 10% para o fornecedor "  estúdio aurora "
    Quando o usuário adquire o jogo "Nave Estelar"
    Então o jogo aparece na biblioteca com o preço pago de 45,00

  Esquema do Cenário: Uma promoção pode misturar categoria, fornecedor e jogos escolhidos
    Dado o jogo "Corrida Veloz" de categoria "Corrida" disponível no catálogo por 20,00
    E o jogo "Nave Estelar" do fornecedor "Estúdio Aurora" disponível no catálogo por 50,00
    E uma promoção vigente de 50% para a categoria "Corrida", o fornecedor "Estúdio Aurora" e o jogo "Cavaleiros do Código"
    Quando o usuário adquire o jogo "<jogo>"
    Então o jogo aparece na biblioteca com o preço pago de <preco>

    Exemplos:
      | jogo                 | preco |
      | Corrida Veloz        | 10,00 |
      | Nave Estelar         | 25,00 |
      | Cavaleiros do Código | 50,00 |

  Cenário: O Administrador não pode adquirir jogos
    Dado um administrador com a conta ativa
    Quando o administrador tenta adquirir o jogo "Cavaleiros do Código"
    Então a aquisição é recusada porque o perfil Administrador não adquire jogos

  Cenário: Com várias promoções vigentes vale o maior desconto, sem somar
    Dado uma promoção vigente de 20% para o jogo "Cavaleiros do Código"
    E uma promoção vigente de 30% para o jogo "Cavaleiros do Código"
    Quando o usuário adquire o jogo "Cavaleiros do Código"
    Então o jogo aparece na biblioteca com o preço pago de 70,00

  Esquema do Cenário: Só vale a promoção dentro da vigência
    Dado uma promoção de 50% para o jogo "Cavaleiros do Código" que <momento>
    Quando o usuário adquire o jogo "Cavaleiros do Código"
    Então o jogo aparece na biblioteca com o preço pago de <preco>

    Exemplos:
      | momento                  | preco  |
      | ainda não começou        | 100,00 |
      | começa exatamente agora  | 50,00  |
      | termina exatamente agora | 100,00 |
      | já terminou              | 100,00 |

  Esquema do Cenário: O preço com desconto é arredondado ao centavo, meio para cima
    Dado o jogo "Pixel Perdido" disponível no catálogo por <preco>
    E uma promoção vigente de <desconto>% para o jogo "Pixel Perdido"
    Quando o usuário adquire o jogo "Pixel Perdido"
    Então o jogo aparece na biblioteca com o preço pago de <pago>

    Exemplos:
      | preco | desconto | pago  |
      | 10,50 | 15       | 8,93  |
      | 59,90 | 33       | 40,13 |

  Cenário: Não é possível adquirir o mesmo jogo duas vezes
    Dado que o usuário já adquiriu o jogo "Cavaleiros do Código"
    Quando o usuário adquire o jogo "Cavaleiros do Código"
    Então a aquisição é recusada porque o jogo já está na biblioteca
    E a biblioteca continua com 1 jogo

  Cenário: Jogo indisponível não pode ser adquirido
    Dado que o jogo "Cavaleiros do Código" foi indisponibilizado
    Quando o usuário adquire o jogo "Cavaleiros do Código"
    Então a aquisição é recusada porque o jogo está indisponível

  Cenário: Jogo indisponibilizado continua na biblioteca de quem o adquiriu
    Dado que o usuário já adquiriu o jogo "Cavaleiros do Código"
    Quando o administrador indisponibiliza o jogo "Cavaleiros do Código"
    Então o jogo continua na biblioteca do usuário
    E o jogo não aparece no catálogo

  Cenário: O preço pago não muda depois da aquisição
    Dado uma promoção vigente de 20% para o jogo "Cavaleiros do Código"
    E que o usuário já adquiriu o jogo "Cavaleiros do Código"
    Quando o administrador encerra a promoção
    E o administrador altera o preço do jogo "Cavaleiros do Código" para 150,00
    Então o jogo aparece na biblioteca com o preço pago de 80,00

  Cenário: Adquirir um jogo gratuito
    Dado o jogo "Tutorial Livre" disponível no catálogo por 0,00
    Quando o usuário adquire o jogo "Tutorial Livre"
    Então o jogo aparece na biblioteca com o preço pago de 0,00

  Cenário: Jogo inexistente
    Quando o usuário adquire um jogo que não existe
    Então a aquisição é recusada porque o jogo não foi encontrado

  Cenário: Os jogos disponíveis para aquisição não incluem os já adquiridos
    Dado o jogo "Torre de Hanói" disponível no catálogo por 30,00
    E que o usuário já adquiriu o jogo "Cavaleiros do Código"
    Quando o usuário consulta os jogos disponíveis para aquisição
    Então a lista contém "Torre de Hanói"
    E a lista não contém "Cavaleiros do Código"

  Cenário: A biblioteca é pessoal
    Dado que outro usuário adquiriu o jogo "Cavaleiros do Código"
    Quando o usuário consulta a própria biblioteca
    Então a biblioteca está vazia
