# -*- coding: utf-8 -*-
"""Conteúdo do modelo de domínio da Fase 1.

É a fonte dos diagramas: edite aqui e rode `python tools/ddd/gerar_diagramas.py`.
Edições feitas direto no arquivo .drawio são sobrescritas na próxima geração.
"""

# Pontos em aberto, a decidir pelo Domain Expert. Os dez da revisão de 27/11/2026 foram
# respondidos e viraram as regras R11 a R18 (ver docs/fase-1/ddd/README.md).
HOTSPOTS = {}


def passo(ator, comando, agregado, regras, evento, *, leitura=None, politica=None,
          externo=None, falhas=(), hotspots=()):
    return {
        "ator": ator, "leitura": leitura, "comando": comando, "agregado": agregado,
        "regras": list(regras), "evento": evento, "politica": politica, "externo": externo,
        "falhas": list(falhas), "hotspots": list(hotspots), "projecoes": [],
    }


def projecoes(ator, *modelos):
    """Coluna sem comando: modelos de leitura atualizados pelo evento da coluna anterior."""
    coluna = passo(ator, None, None, (), None)
    coluna["projecoes"] = [{"nome": nome, "regras": regras} for nome, regras in modelos]
    return coluna


FLUXOS = [
    {
        "arquivo": "02-es-criacao-de-usuarios",
        "titulo": "Event Storming: criação de usuários",
        "subtitulo": "Do administrador inicial ao primeiro acesso. Fluxo obrigatório da Fase 1.",
        "passos": [
            passo("Sistema (na inicialização)", "Criar administrador inicial", "Usuário",
                  ["Dados vêm da configuração (R1)", "Não promove conta existente"],
                  "Administrador inicial criado",
                  falhas=["Startup interrompido: senha fraca na configuração"]),
            passo("Visitante", "Pré-cadastrar usuário", "Usuário",
                  ["E-mail válido e único (R2)", "Senha: 8+ com letra, número e especial",
                   "Perfil sempre Usuário (R1)"],
                  "Usuário pré-cadastrado",
                  politica="Sempre que houver pré-cadastro, entregar o token de ativação",
                  externo="E-mail: não integrado. Na demonstração o token volta na resposta (R10)",
                  falhas=["Cadastro recusado: e-mail inválido",
                          "Cadastro recusado: senha fraca",
                          "Cadastro recusado: e-mail em uso"]),
            passo("Visitante com o token", "Ativar conta", "Usuário",
                  ["Token de uso único (R9)", "Conta passa a Ativa"],
                  "Usuário ativado",
                  falhas=["Ativação recusada: token inválido ou já usado"]),
            passo("Usuário", "Autenticar", "Usuário",
                  ["Conta ativa", "Senha confere com o hash"],
                  "Acesso concedido (JWT)",
                  falhas=["Acesso negado: credencial inválida ou conta inativa"]),
            passo("Administrador", "Cadastrar usuário pelo painel", "Usuário",
                  ["Admin escolhe o perfil (R13)", "A conta já nasce ativa (R13)",
                   "E-mail único (R2) e senha forte"],
                  "Usuário cadastrado pelo Admin",
                  leitura="Lista de usuários",
                  falhas=["Cadastro recusado: e-mail em uso"]),
        ],
    },
    {
        "arquivo": "03-es-criacao-de-jogos",
        "titulo": "Event Storming: criação de jogos",
        "subtitulo": "Cadastro e ciclo de vida de um jogo no catálogo. Fluxo obrigatório da Fase 1.",
        "passos": [
            passo("Administrador", "Cadastrar jogo", "Jogo",
                  ["Nome único (R8)", "Preço de zero para cima, sem teto (R8)",
                   "Gênero obrigatório; fornecedor opcional", "Passa a aparecer no catálogo"],
                  "Jogo cadastrado",
                  leitura="Catálogo (visão do Admin)",
                  falhas=["Cadastro recusado: nome em uso",
                          "Cadastro recusado: preço inválido",
                          "Acesso negado: perfil Usuário"]),
            passo("Administrador", "Atualizar jogo", "Jogo",
                  ["Mesmas regras do cadastro", "Não muda a disponibilidade (R17)",
                   "Preço já pago não muda (R3)"],
                  "Jogo atualizado",
                  falhas=["Atualização recusada: nome em uso"]),
            passo("Administrador", "Excluir (indisponibilizar) jogo", "Jogo",
                  ["Não apaga o registro (R5)", "Segue nas bibliotecas de quem tem",
                   "Sai do catálogo do usuário"],
                  "Jogo indisponibilizado"),
            passo("Administrador", "Disponibilizar jogo novamente", "Jogo",
                  ["Só por ação explícita do Admin (R17)", "Volta ao catálogo"],
                  "Jogo disponibilizado"),
        ],
    },
    {
        "arquivo": "04-es-administracao-de-usuarios",
        "titulo": "Event Storming: perfil e administração de usuários",
        "subtitulo": "O que acontece depois que a conta existe.",
        "passos": [
            passo("Usuário", "Atualizar o próprio perfil", "Usuário",
                  ["Alvo é o dono do JWT", "E-mail continua único (R2)"],
                  "Perfil atualizado",
                  falhas=["Atualização recusada: e-mail em uso"]),
            passo("Administrador", "Alterar perfil de acesso", "Usuário",
                  ["Só Admin promove (R1)", "Perfis: Usuário ou Administrador",
                   "Não vale para a própria conta (R14)"],
                  "Perfil de acesso alterado",
                  leitura="Lista de usuários",
                  falhas=["Alteração recusada: o próprio perfil"]),
            passo("Administrador", "Desativar conta", "Usuário",
                  ["É também o excluir usuário (R11)", "Invalida token pendente (R9)",
                   "Biblioteca é preservada", "Login já feito vale até expirar, no máximo 2 h (R12)",
                   "Não vale para a própria conta (R14)"],
                  "Usuário desativado",
                  falhas=["Desativação recusada: a própria conta"]),
            passo("Administrador", "Reativar conta", "Usuário",
                  ["Só Admin reativa (R9)"],
                  "Usuário reativado"),
        ],
    },
    {
        "arquivo": "05-es-promocoes",
        "titulo": "Event Storming: promoções",
        "subtitulo": "Criação e ciclo de vida de uma promoção.",
        "passos": [
            passo("Administrador", "Criar promoção", "Promoção",
                  ["Título e pelo menos um alvo (R6)",
                   "Alvos combináveis: categorias, fornecedores e jogos (R6)",
                   "Desconto inteiro de 1% a 90% (R6)", "Vale do início até antes do fim (R15)",
                   "Várias vigentes: vale o maior desconto (R7)"],
                  "Promoção criada",
                  leitura="Catálogo (visão do Admin)",
                  falhas=["Recusada: desconto fora da faixa", "Recusada: período inválido",
                          "Recusada: sem alvo ou jogo inexistente"]),
            passo("Administrador", "Alterar promoção", "Promoção",
                  ["Mesmas regras da criação", "Preço já pago não muda (R3)"],
                  "Promoção alterada",
                  leitura="Lista de promoções",
                  falhas=["Alteração recusada: promoção encerrada"]),
            passo("Administrador", "Encerrar promoção", "Promoção",
                  ["É também o excluir promoção: nada é apagado (R16)", "Deixa de valer na hora",
                   "O preço do catálogo volta ao normal"],
                  "Promoção encerrada",
                  falhas=["Encerramento recusado: já encerrada"]),
        ],
    },
    {
        "arquivo": "06-es-aquisicao-e-biblioteca",
        "titulo": "Event Storming: aquisição de jogos e biblioteca",
        "subtitulo": "Módulo escolhido para o BDD. Aquisição imediata, sem pagamento (R3).",
        "passos": [
            passo("Usuário", "Adquirir jogo", "Biblioteca",
                  ["Só perfil Usuário (R18)", "Jogo disponível (R5)", "Sem repetição (R4)",
                   "Registra o preço pago (R3)",
                   "Preço pago: o vigente, com o maior desconto ativo (R7)"],
                  "Jogo adquirido",
                  leitura="Disponíveis para mim, com preço vigente",
                  externo="Pagamento: fora da Fase 1 (R3)",
                  falhas=["Aquisição recusada: já está na biblioteca",
                          "Aquisição recusada: jogo indisponível",
                          "Aquisição recusada: jogo inexistente",
                          "Aquisição recusada: perfil Administrador"]),
            projecoes("Usuário",
                      ("Minha biblioteca",
                       ["Inclui jogos hoje indisponíveis (R5)", "Mostra o preço pago"]),
                      ("Disponíveis para mim",
                       ["Sem os indisponíveis e os já adquiridos"])),
        ],
    },
]

# Big Picture: (coluna na linha do tempo, evento, é pivotal)
LINHA_DO_TEMPO = [
    ("Identidade e Acesso", [
        (0, "Administrador inicial criado", False),
        (3, "Usuário pré-cadastrado", False),
        (4, "Usuário ativado", True),
        (5, "Acesso concedido", False),
        (7, "Perfil atualizado", False),
        (8, "Usuário cadastrado pelo Admin", False),
        (10, "Perfil de acesso alterado", False),
        (11, "Usuário desativado", False),
        (12, "Usuário reativado", False),
    ]),
    ("Catálogo", [
        (1, "Jogo cadastrado", True),
        (2, "Promoção criada", False),
        (7, "Jogo atualizado", False),
        (8, "Promoção alterada", False),
        (9, "Promoção encerrada", False),
        (10, "Jogo indisponibilizado", False),
        (11, "Jogo disponibilizado", False),
    ]),
    ("Biblioteca", [
        (6, "Jogo adquirido", True),
    ]),
]

# (faixa, coluna, hotspots)
HOTSPOTS_NO_TEMPO = []

# Domain Storytelling (opcional do enunciado). Cada frase é
# (ator, atividade, objeto de trabalho, preposição, destinatário, regra que vale ali).
HISTORIAS = [
    {
        "arquivo": "09-ds-entrada-na-plataforma",
        "titulo": "Domain Storytelling: uma pessoa entra na plataforma",
        "subtitulo": "Do cadastro ao primeiro acesso, como o sistema funciona nesta fase.",
        "atores": {"Visitante": "pessoa", "Usuário": "pessoa", "Plataforma FCG": "sistema"},
        "frases": [
            ("Visitante", "informa", "Nome, e-mail e senha", "à", "Plataforma FCG",
             "E-mail válido e único (R2) e senha forte"),
            ("Plataforma FCG", "cria", "Conta pendente, de perfil Usuário", "para o", "Visitante",
             "O cadastro público nunca cria um Administrador (R1)"),
            ("Plataforma FCG", "entrega", "Token de ativação", "ao", "Visitante",
             "Sem e-mail nesta fase: na demonstração, o token volta na resposta (R10)"),
            ("Visitante", "apresenta", "Token de ativação", "à", "Plataforma FCG",
             "Vale uma única vez (R9)"),
            ("Plataforma FCG", "ativa", "Conta", "do", "Usuário",
             "A partir daqui, o Visitante é um Usuário"),
            ("Usuário", "informa", "E-mail e senha", "à", "Plataforma FCG",
             "Só contas ativas entram"),
            ("Plataforma FCG", "entrega", "Credencial de acesso (JWT)", "ao", "Usuário",
             "Vale até 2 horas, mesmo que a conta mude depois (R12)"),
        ],
    },
    {
        "arquivo": "10-ds-do-jogo-a-biblioteca",
        "titulo": "Domain Storytelling: um jogo chega à biblioteca",
        "subtitulo": "Da publicação pelo Administrador à biblioteca de quem adquiriu.",
        "atores": {"Administrador": "pessoa", "Usuário": "pessoa", "Plataforma FCG": "sistema"},
        "frases": [
            ("Administrador", "cadastra", "Jogo: nome, gênero, fornecedor e preço", "na",
             "Plataforma FCG", "Nome único e preço de zero para cima (R8)"),
            ("Administrador", "cria", "Promoção: desconto, vigência e alvo", "na", "Plataforma FCG",
             "De 1% a 90%, por categoria, fornecedor ou jogos escolhidos (R6)"),
            ("Usuário", "consulta", "Catálogo", "na", "Plataforma FCG", "Só aparecem jogos disponíveis"),
            ("Plataforma FCG", "mostra", "Preço vigente de cada jogo", "ao", "Usuário",
             "Vale o maior desconto, sem somar (R7)"),
            ("Usuário", "adquire", "Jogo, pelo preço vigente", "na", "Plataforma FCG",
             "Sem pagamento (R3) e sem repetir (R4). Administrador não adquire (R18)"),
            ("Plataforma FCG", "guarda", "Item da biblioteca, com o preço pago", "do", "Usuário",
             "O preço pago não muda depois (R3)"),
            ("Usuário", "consulta", "Biblioteca", "na", "Plataforma FCG", "Só os próprios jogos"),
            ("Administrador", "exclui", "Jogo do catálogo", "na", "Plataforma FCG",
             "Nada é apagado: quem adquiriu continua com o jogo (R5)"),
        ],
    },
]

AGREGADOS = [
    {
        "nome": "Usuário",
        "classe": "Usuario",
        "estado": ["Nome", "Email (VO)", "Senha (VO, guardada como hash)", "Perfil de acesso",
                   "Situação: pendente, ativa ou desativada", "Token de ativação"],
        "comportamentos": ["CriarAdministradorInicial", "PreCadastrar", "CadastrarPorAdmin",
                           "Ativar(token)", "Autenticar(senha)", "AtualizarPerfil",
                           "AlterarPerfilDeAcesso", "Desativar", "Reativar"],
        "invariantes": ["E-mail único (R2)", "Cadastro público é sempre Usuário (R1)",
                        "Token de uso único (R9)", "Excluir é desativar (R11)",
                        "Admin não age sobre si (R14)"],
        "eventos": ["AdministradorInicialCriado", "UsuarioPreCadastrado",
                    "UsuarioCadastradoPeloAdmin", "UsuarioAtivado", "AcessoConcedido",
                    "PerfilAtualizado", "PerfilDeAcessoAlterado", "UsuarioDesativado",
                    "UsuarioReativado"],
    },
    {
        "nome": "Jogo",
        "classe": "Jogo",
        "estado": ["Nome", "Gênero (a categoria)", "Fornecedor (opcional)", "Descrição",
                   "Preco (VO)", "Disponível"],
        "comportamentos": ["Cadastrar", "Atualizar", "Indisponibilizar", "Disponibilizar"],
        "invariantes": ["Nome único (R8)", "Preço de zero para cima (R8)",
                        "Nunca é apagado (R5)", "Só volta por ação explícita (R17)"],
        "eventos": ["JogoCadastrado", "JogoAtualizado", "JogoIndisponibilizado",
                    "JogoDisponibilizado"],
    },
    {
        "nome": "Promoção",
        "classe": "Promocao",
        "estado": ["Título", "Descrição", "Desconto (VO)", "PeriodoDeVigencia (VO)",
                   "AlvoDaPromocao (VO):", "  categorias, fornecedores", "  e jogos escolhidos"],
        "comportamentos": ["Criar", "Alterar", "Encerrar", "EstaVigente(instante)",
                           "Abrange(jogo)"],
        "invariantes": ["Desconto inteiro de 1% a 90% (R6)", "Início antes do fim (R15)",
                        "Pelo menos um alvo (R6)", "Excluir é encerrar (R16)"],
        "eventos": ["PromocaoCriada", "PromocaoAlterada", "PromocaoEncerrada"],
    },
    {
        "nome": "Biblioteca",
        "classe": "Biblioteca",
        "estado": ["UsuarioId (identidade)", "Itens: ItemDaBiblioteca", "  JogoId",
                   "  Preço pago (Preco)", "  PromocaoId (opcional)", "  Data de aquisição"],
        "comportamentos": ["Adquirir(jogo, preço vigente, instante)", "Possui(jogoId)"],
        "invariantes": ["Sem jogo repetido (R4)", "Só jogo disponível (R5)",
                        "Preço pago é imutável (R3)", "Administrador não adquire (R18)"],
        "eventos": ["JogoAdquirido"],
    },
]
