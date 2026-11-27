# -*- coding: utf-8 -*-
"""Conteúdo do modelo de domínio da Fase 1.

É a fonte dos diagramas: edite aqui e rode `python tools/ddd/gerar_diagramas.py`.
Edições feitas direto no arquivo .drawio são sobrescritas na próxima geração.
"""

# Pontos em aberto, a decidir pelo Domain Expert. "curto" aparece no quadro.
HOTSPOTS = {
    "H1": "Excluir usuário é desativar?",
    "H2": "Como nasce a conta criada pelo Admin?",
    "H3": "Admin pode rebaixar ou desativar a si mesmo?",
    "H4": "O preço continua limitado a 1000?",
    "H5": "Limites da vigência e arredondamento?",
    "H6": "Promoção pode ser alterada e encerrada?",
    "H7": "Quais jogos entram em uma promoção?",
    "H8": "Jogo excluído pode voltar?",
    "H9": "Admin também adquire jogos?",
    "H10": "Desativar derruba o JWT já emitido?",
}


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
                  ["Admin escolhe o perfil", "E-mail único (R2) e senha forte"],
                  "Usuário cadastrado pelo Admin",
                  leitura="Lista de usuários",
                  falhas=["Cadastro recusado: e-mail em uso"],
                  hotspots=["H2"]),
        ],
    },
    {
        "arquivo": "03-es-criacao-de-jogos",
        "titulo": "Event Storming: criação de jogos",
        "subtitulo": "Cadastro e ciclo de vida de um jogo no catálogo. Fluxo obrigatório da Fase 1.",
        "passos": [
            passo("Administrador", "Cadastrar jogo", "Jogo",
                  ["Nome único (R8)", "Preço maior ou igual a zero (R8)", "Gênero obrigatório",
                   "Passa a aparecer no catálogo"],
                  "Jogo cadastrado",
                  leitura="Catálogo (visão do Admin)",
                  falhas=["Cadastro recusado: nome em uso",
                          "Cadastro recusado: preço inválido",
                          "Acesso negado: perfil Usuário"],
                  hotspots=["H4"]),
            passo("Administrador", "Atualizar jogo", "Jogo",
                  ["Mesmas regras do cadastro", "Preço já pago não muda (R3)"],
                  "Jogo atualizado",
                  falhas=["Atualização recusada: nome em uso"]),
            passo("Administrador", "Excluir (indisponibilizar) jogo", "Jogo",
                  ["Não apaga o registro (R5)", "Segue nas bibliotecas de quem tem",
                   "Sai do catálogo do usuário"],
                  "Jogo indisponibilizado"),
            passo("Administrador", "Disponibilizar jogo novamente", "Jogo",
                  ["Volta ao catálogo"],
                  "Jogo disponibilizado",
                  hotspots=["H8"]),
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
                  ["Só Admin promove (R1)", "Perfis: Usuário ou Administrador"],
                  "Perfil de acesso alterado",
                  leitura="Lista de usuários",
                  falhas=["Alteração recusada: o próprio perfil"],
                  hotspots=["H3"]),
            passo("Administrador", "Desativar conta", "Usuário",
                  ["Invalida token pendente (R9)", "Biblioteca é preservada"],
                  "Usuário desativado",
                  politica="Proposta (H10): ao desativar, negar o acesso imediatamente",
                  falhas=["Desativação recusada: a própria conta"],
                  hotspots=["H10", "H1"]),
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
                  ["Título e 1 ou mais jogos (R6)", "Desconto de 1% a 90% (R6)",
                   "Início antes do fim (R6)",
                   "Várias vigentes: vale o maior desconto (R7)"],
                  "Promoção criada",
                  leitura="Catálogo (visão do Admin)",
                  falhas=["Recusada: desconto fora da faixa", "Recusada: período inválido",
                          "Recusada: sem jogos ou jogo inexistente"],
                  hotspots=["H5", "H7"]),
            passo("Administrador", "Alterar promoção", "Promoção",
                  ["Mesmas regras da criação", "Preço já pago não muda (R3)"],
                  "Promoção alterada",
                  leitura="Lista de promoções",
                  hotspots=["H6"]),
            passo("Administrador", "Encerrar promoção", "Promoção",
                  ["Fim passa a ser agora", "O preço do catálogo volta ao normal"],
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
                  ["Jogo disponível (R5)", "Sem repetição (R4)",
                   "Registra o preço pago (R3)",
                   "Preço pago: o vigente, com o maior desconto ativo (R7)"],
                  "Jogo adquirido",
                  leitura="Disponíveis para mim, com preço vigente",
                  externo="Pagamento: fora da Fase 1 (R3)",
                  falhas=["Aquisição recusada: já está na biblioteca",
                          "Aquisição recusada: jogo indisponível",
                          "Aquisição recusada: jogo inexistente"],
                  hotspots=["H9"]),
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
HOTSPOTS_NO_TEMPO = [
    ("Identidade e Acesso", 1, ["H2", "H3"]),
    ("Identidade e Acesso", 9, ["H1", "H10"]),
    ("Catálogo", 3, ["H5", "H7"]),
    ("Catálogo", 5, ["H4", "H6", "H8"]),
    ("Biblioteca", 7, ["H9"]),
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
                        "Token de uso único (R9)"],
        "eventos": ["AdministradorInicialCriado", "UsuarioPreCadastrado",
                    "UsuarioCadastradoPeloAdmin", "UsuarioAtivado", "AcessoConcedido",
                    "PerfilAtualizado", "PerfilDeAcessoAlterado", "UsuarioDesativado",
                    "UsuarioReativado"],
    },
    {
        "nome": "Jogo",
        "classe": "Jogo",
        "estado": ["Nome", "Gênero", "Descrição", "Preco (VO)", "Disponível"],
        "comportamentos": ["Cadastrar", "Atualizar", "Indisponibilizar", "Disponibilizar"],
        "invariantes": ["Nome único (R8)", "Preço maior ou igual a zero (R8)",
                        "Nunca é apagado (R5)"],
        "eventos": ["JogoCadastrado", "JogoAtualizado", "JogoIndisponibilizado",
                    "JogoDisponibilizado"],
    },
    {
        "nome": "Promoção",
        "classe": "Promocao",
        "estado": ["Título", "Descrição", "Desconto (VO)", "PeriodoDeVigencia (VO)",
                   "Jogos participantes (IDs)"],
        "comportamentos": ["Criar", "Alterar", "Encerrar", "EstaVigente(instante)",
                           "Abrange(jogoId)"],
        "invariantes": ["Desconto de 1% a 90% (R6)", "Início antes do fim (R6)",
                        "Pelo menos um jogo (R6)"],
        "eventos": ["PromocaoCriada", "PromocaoAlterada", "PromocaoEncerrada"],
    },
    {
        "nome": "Biblioteca",
        "classe": "Biblioteca",
        "estado": ["UsuarioId (identidade)", "Itens: ItemDaBiblioteca", "  JogoId",
                   "  Preço pago (Preco)", "  PromocaoId (opcional)", "  Data de aquisição"],
        "comportamentos": ["Adquirir(jogo, preço vigente, instante)", "Possui(jogoId)"],
        "invariantes": ["Sem jogo repetido (R4)", "Só jogo disponível (R5)",
                        "Preço pago é imutável (R3)"],
        "eventos": ["JogoAdquirido"],
    },
]
