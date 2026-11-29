# -*- coding: utf-8 -*-
"""Gera os diagramas DDD da Fase 1 a partir de modelo.py.

Saída em docs/fase-1/ddd/diagramas: um SVG por quadro e um .drawio com todos eles.
Com --png também renderiza os PNGs usando o Microsoft Edge instalado (sem downloads).

Uso:
    python tools/ddd/gerar_diagramas.py [--png]
"""
import argparse
import html
import subprocess
import sys
import tempfile
import textwrap
import time
from pathlib import Path
from xml.sax.saxutils import escape, quoteattr

sys.path.insert(0, str(Path(__file__).resolve().parent))
import modelo  # noqa: E402

RAIZ = Path(__file__).resolve().parents[2]
SAIDA = RAIZ / "docs" / "fase-1" / "ddd" / "diagramas"
EDGE = [Path(r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"),
        Path(r"C:\Program Files\Microsoft\Edge\Application\msedge.exe")]

# Cores da notação de Event Storming: (preenchimento, borda, texto)
CORES = {
    "evento": ("#FFB74D", "#E65100", "#1B1B1B"),
    "alternativo": ("#FFE0B2", "#E65100", "#1B1B1B"),
    "comando": ("#90CAF9", "#1565C0", "#1B1B1B"),
    "agregado": ("#FFF176", "#F9A825", "#1B1B1B"),
    "ator": ("#FFF9C4", "#A68B00", "#1B1B1B"),
    "politica": ("#CE93D8", "#6A1B9A", "#1B1B1B"),
    "leitura": ("#A5D6A7", "#2E7D32", "#1B1B1B"),
    "externo": ("#F8BBD0", "#AD1457", "#1B1B1B"),
    "hotspot": ("#C62828", "#7F0000", "#FFFFFF"),
    "contexto": ("#E3F2FD", "#1565C0", "#1B1B1B"),
    "fronteira": ("none", "#546E7A", "#37474F"),
    "nota": ("#ECEFF1", "#78909C", "#1B1B1B"),
    "texto": ("none", "none", "#263238"),
    # Domain Storytelling: atores (pessoa ou sistema) e objetos de trabalho.
    "pessoa": ("#FFF9C4", "#A68B00", "#1B1B1B"),
    "sistema": ("#E3F2FD", "#1565C0", "#1B1B1B"),
    "documento": ("#FFFFFF", "#455A64", "#1B1B1B"),
}
LARGURA_DO_ICONE = 34
LEGENDA = [("ator", "Ator"), ("leitura", "Modelo de leitura"), ("comando", "Comando"),
           ("agregado", "Agregado e regras"), ("evento", "Evento de domínio"),
           ("alternativo", "Evento alternativo (recusa)"), ("politica", "Política"),
           ("externo", "Sistema externo"), ("hotspot", "Hotspot (em aberto)")]


class Quadro:
    def __init__(self, arquivo, largura, altura):
        self.arquivo, self.largura, self.altura = arquivo, largura, altura
        self.formas, self.setas = [], []

    def forma(self, tipo, x, y, w, h, titulo="", linhas=(), fs=13, negrito=True,
              alinhamento="meio", tracejado=False, topo=False, destaque=False):
        ident = f"n{len(self.formas) + 1}"
        self.formas.append(dict(id=ident, tipo=tipo, x=x, y=y, w=w, h=h, titulo=titulo,
                                linhas=list(linhas), fs=fs, negrito=negrito,
                                alinhamento=alinhamento, tracejado=tracejado, topo=topo,
                                destaque=destaque))
        return ident

    def texto(self, x, y, w, h, titulo, fs=13, negrito=False, alinhamento="esquerda"):
        return self.forma("texto", x, y, w, h, titulo, fs=fs, negrito=negrito,
                          alinhamento=alinhamento)

    def seta(self, origem, destino, rotulo="", tracejada=False, pontos=None):
        self.setas.append(dict(origem=origem, destino=destino, rotulo=rotulo,
                               tracejada=tracejada, pontos=pontos))

    def por_id(self, ident):
        return next(f for f in self.formas if f["id"] == ident)

    def legenda(self, x, y, itens=LEGENDA, por_linha=5, largura=190):
        for i, (tipo, nome) in enumerate(itens):
            cx = x + (i % por_linha) * largura
            cy = y + (i // por_linha) * 26
            self.forma(tipo, cx, cy, 20, 18, tracejado=(tipo == "alternativo"))
            self.texto(cx + 26, cy, largura - 30, 18, nome, fs=12)


def quebrar(texto, largura, fs, negrito):
    recuo = len(texto) - len(texto.lstrip(" "))
    colunas = max(6, int((largura - 14) / (fs * (0.58 if negrito else 0.53))))
    partes = textwrap.wrap(texto.strip(), colunas, break_long_words=False) or [""]
    return ["\u00a0" * recuo * 2 + p for p in partes]


def layout_texto(f):
    """Linhas já quebradas: (texto, tamanho, negrito)."""
    saida = []
    if f["titulo"]:
        saida += [(t, f["fs"], f["negrito"]) for t in quebrar(f["titulo"], f["w"], f["fs"], f["negrito"])]
    for linha in f["linhas"]:
        fs = f["fs"] - 2
        saida += [(t, fs, False) for t in quebrar(linha, f["w"], fs, False)]
    return saida


# ------------------------------------------------------------------ quadros --

def altura_do_texto(titulo, linhas, largura, fs):
    forma = dict(titulo=titulo, linhas=linhas, w=largura, fs=fs, negrito=True)
    return sum(tamanho * 1.28 for _, tamanho, _ in layout_texto(forma))


def quadro_fluxo(fluxo):
    col, margem = 250, 165
    passos = fluxo["passos"]
    largura = max(margem + len(passos) * col + 20, 1160)
    tem_hotspot = any(p["hotspots"] for p in passos)
    max_falhas = max([len(p["falhas"]) for p in passos] + [1])
    # a faixa do agregado cresce conforme o número de regras
    alt_agregado = max([156] + [
        int(altura_do_texto(p["agregado"], ["\u2022 " + r for r in p["regras"]], 230, 14)) + 22
        for p in passos if p["agregado"]])

    y_agregado = 298
    y_evento = y_agregado + alt_agregado + 18
    y_politica = y_evento + 94
    y_externo = y_politica + 104
    y_recusas = y_externo + 94
    y_hotspots = y_recusas + max_falhas * 50 + 14
    fim = y_hotspots + (134 if tem_hotspot else 0)

    faixas = [("Ator e leitura", 112, 84), ("Comando", 204, 78),
              ("Agregado e regras", y_agregado - 2, alt_agregado),
              ("Evento de domínio", y_evento - 2, 78), ("Política", y_politica - 4, 92),
              ("Sistema externo", y_externo - 2, 80), ("Recusas", y_recusas - 2, max_falhas * 50)]
    if tem_hotspot:
        faixas.append(("Hotspots", y_hotspots - 2, 130))

    q = Quadro(fluxo["arquivo"], largura, fim + 74)
    q.texto(20, 14, largura - 40, 30, fluxo["titulo"], fs=22, negrito=True)
    q.texto(20, 48, largura - 40, 22, fluxo["subtitulo"], fs=13)
    legenda_tempo = "Linha do tempo: da esquerda para a direita \u2192"
    if tem_hotspot:
        legenda_tempo += "   |   Onde há hotspot, o quadro desenha a recomendação, ainda não aprovada."
    q.texto(20, 78, largura - 40, 20, legenda_tempo, fs=12)
    for nome, y, h in faixas:
        q.texto(14, y, 140, h, nome, fs=13, negrito=True)

    evento_anterior = None
    for i, p in enumerate(passos):
        x = margem + i * col
        if p["projecoes"]:
            q.forma("ator", x + 40, 118, 150, 72, p["ator"], fs=13)
            for j, projecao in enumerate(p["projecoes"]):
                leitura = q.forma("leitura", x, y_evento - 10 + j * 112, 230, 100, projecao["nome"],
                                  projecao["regras"], fs=14)
                q.seta(evento_anterior, leitura)
            continue
        if p["leitura"]:
            q.forma("ator", x, 118, 96, 72, p["ator"], fs=12)
            q.forma("leitura", x + 104, 118, 126, 72, p["leitura"], fs=12)
        else:
            q.forma("ator", x + 40, 118, 150, 72, p["ator"], fs=13)
        cmd = q.forma("comando", x, 207, 230, 72, f"{i + 1}. {p['comando']}", fs=14)
        agg = q.forma("agregado", x, y_agregado, 230, alt_agregado - 4, p["agregado"],
                      ["\u2022 " + r for r in p["regras"]], fs=14, topo=True)
        evt = q.forma("evento", x, y_evento, 230, 72, p["evento"], fs=14)
        evento_anterior = evt
        q.seta(cmd, agg)
        q.seta(agg, evt)
        if p["politica"]:
            pol = q.forma("politica", x, y_politica, 230, 84, p["politica"], fs=13, negrito=False)
            q.seta(evt, pol)
        if p["externo"]:
            q.forma("externo", x, y_externo, 230, 78, p["externo"], fs=12, negrito=False)
        for j, falha in enumerate(p["falhas"]):
            q.forma("alternativo", x, y_recusas + j * 50, 230, 44, falha, fs=12, negrito=False,
                    tracejado=True)
        for j, h in enumerate(p["hotspots"][:2]):
            q.forma("hotspot", x, y_hotspots + j * 66, 230, 58, f"{h}: {modelo.HOTSPOTS[h]}", fs=12)

    itens = [item for item in LEGENDA if tem_hotspot or item[0] != "hotspot"]
    q.legenda(20, fim + 12, itens=itens, por_linha=max(5, (largura - 40) // 215), largura=215)
    return q


def quadro_big_picture():
    col, margem, w = 148, 190, 134
    largura = margem + 13 * col + 20
    q = Quadro("01-es-big-picture", largura, 700)
    q.texto(20, 14, 900, 30, "Event Storming: visão geral (Big Picture)", fs=22, negrito=True)
    q.texto(20, 48, 1400, 22, "Eventos de domínio em ordem cronológica, por módulo do monólito. "
            "Borda grossa marca evento pivotal.", fs=13)
    topo = {"Identidade e Acesso": 92, "Catálogo": 300, "Biblioteca": 508}
    for faixa, eventos in modelo.LINHA_DO_TEMPO:
        y = topo[faixa]
        q.forma("fronteira", 14, y, largura - 28, 190, tracejado=True)
        q.texto(26, y + 10, 150, 60, faixa, fs=15, negrito=True)
        for coluna, nome, pivotal in eventos:
            q.forma("evento", margem + coluna * col, y + 24, w, 74, nome, fs=13, destaque=pivotal)
    for faixa, coluna, codigos in modelo.HOTSPOTS_NO_TEMPO:
        y = topo[faixa] + 110
        q.forma("hotspot", margem + coluna * col, y, w * 2 - 2, 72, "",
                [f"{c}: {modelo.HOTSPOTS[c]}" for c in codigos], fs=13)
    itens = [("evento", "Evento de domínio")]
    if modelo.HOTSPOTS_NO_TEMPO:
        itens.append(("hotspot", "Hotspot (em aberto)"))
    q.legenda(margem, 668, itens=itens, por_linha=2, largura=220)
    return q


def quadro_contexto():
    q = Quadro("07-mapa-de-contexto", 1400, 800)
    q.texto(20, 14, 900, 30, "Mapa de contexto: Fase 1", fs=22, negrito=True)
    q.texto(20, 48, 1300, 22, "Três módulos dentro de um monólito. U = fornecedor (upstream), "
            "D = consumidor (downstream). As chamadas entre módulos são em processo, por portas.", fs=13)
    monolito = q.forma("fronteira", 40, 100, 1020, 560, tracejado=True)
    q.texto(56, 108, 700, 24, "Monólito FCG: uma API, um banco SQL Server", fs=14, negrito=True)
    ident = q.forma("contexto", 400, 160, 300, 130, "Identidade e Acesso",
                    ["Agregado: Usuário", "Cadastro, ativação, autenticação e administração"], fs=16)
    catalogo = q.forma("contexto", 90, 420, 320, 150, "Catálogo",
                       ["Agregados: Jogo e Promoção", "Serviço de domínio: PoliticaDePreco",
                        "Preço vigente de cada jogo"], fs=16)
    biblioteca = q.forma("contexto", 690, 420, 320, 150, "Biblioteca",
                         ["Agregado: Biblioteca", "Aquisição e consulta dos jogos do usuário"], fs=16)
    q.seta(ident, catalogo, "U \u2192 D: identidade e perfil (JWT)")
    q.seta(ident, biblioteca, "U \u2192 D: UsuarioId")
    q.seta(catalogo, biblioteca, "U \u2192 D (cliente/fornecedor): disponibilidade e preço vigente")
    q.forma("nota", 380, 592, 340, 54, "Shared Kernel", ["Result<T>, DomainError, DomainEvent"], fs=14)
    email = q.forma("externo", 1120, 180, 240, 90, "Serviço de e-mail",
                    ["Não integrado na Fase 1 (R10)"], fs=14)
    q.forma("externo", 1120, 450, 240, 90, "Pagamento", ["Fora da Fase 1 (R3)"], fs=14)
    q.forma("nota", 1120, 590, 240, 70, "Fases seguintes",
            ["Matchmaking e gestão de servidores"], fs=14)
    q.seta(ident, email, "token de ativação (futuro)", tracejada=True)
    mongo = q.forma("externo", 1120, 316, 240, 90, "MongoDB (opcional)",
                    ["Cópia dos eventos de domínio"], fs=14)
    # Sem rótulo: a seta é curta, e a caixa já diz o que vai para lá.
    q.seta(monolito, mongo, tracejada=True)
    q.legenda(40, 700, itens=[("contexto", "Contexto delimitado (módulo)"), ("externo", "Sistema externo"),
                              ("nota", "Anotação")], por_linha=3, largura=260)
    return q


def quadro_camadas():
    q = Quadro("11-camadas", 1420, 900)
    q.texto(20, 14, 900, 30, "Camadas do monólito", fs=22, negrito=True)
    q.texto(20, 48, 1380, 22, "As dependências apontam para dentro: a seta sai de quem usa. Os testes de "
            "arquitetura (ArchUnitNET) quebram o build se uma camada de dentro enxergar uma de fora.", fs=13)
    camadas = [
        (100, 150, "API", ["Controllers REST: conta, catálogo, biblioteca e administração",
                           "GraphQL de leitura do catálogo e Swagger",
                           "Middlewares: correlation id, erros em problem+json e usuário no log",
                           "Métricas em /metrics e raiz de composição (injeção de dependência)"]),
        (300, 150, "Infrastructure", ["EF Core: MainDbContext, repositórios e 7 migrations",
                                      "Consulta da biblioteca em EF Core ou Dapper",
                                      "Hash de senha com PBKDF2",
                                      "Eventos no log e, se configurado, no MongoDB"]),
        (500, 140, "Application", ["Casos de uso: usuários, jogos, promoções, catálogo e biblioteca",
                                   "Portas: publicação de eventos, correlação e leitura da biblioteca",
                                   "Sem nenhum pacote NuGet"]),
        (690, 150, "Domain", ["Agregados Usuario, Jogo, Promocao e Biblioteca; Value Objects",
                              "PoliticaDePreco, eventos de domínio e Result<T>",
                              "Interfaces de repositório e de hash de senha",
                              "Sem nenhum pacote NuGet"]),
    ]
    caixas = [q.forma("contexto", 60, y, 860, h, nome, linhas, fs=17) for y, h, nome, linhas in camadas]
    for de, para in zip(caixas, caixas[1:]):
        q.seta(de, para)
    cliente = q.forma("externo", 1040, 90, 320, 62, "Clientes", ["Swagger UI, GraphQL ou HTTP"], fs=14)
    metricas = q.forma("externo", 1040, 184, 320, 62, "Prometheus e Grafana", ["Leem /metrics"], fs=14)
    sql = q.forma("externo", 1040, 316, 320, 62, "SQL Server", ["Fonte dos dados"], fs=14)
    mongo = q.forma("externo", 1040, 400, 320, 62, "MongoDB (opcional)", ["Cópia dos eventos"], fs=14)
    api, infra = caixas[0], caixas[1]
    q.seta(cliente, api)
    q.seta(metricas, api)
    q.seta(infra, sql)
    q.seta(infra, mongo, tracejada=True)
    q.forma("nota", 1040, 520, 320, 100, "A API também chama a Application",
            ["Os controllers e o GraphQL usam os casos de uso. Nenhuma camada usa a de cima."], fs=14)
    q.legenda(60, 860, itens=[("contexto", "Projeto do monólito"), ("externo", "Fora do código"),
                              ("nota", "Anotação")], por_linha=3, largura=260)
    return q


def quadro_agregados():
    col = 345
    q = Quadro("08-agregados", 40 + 4 * col, 1050)
    q.texto(20, 14, 900, 30, "Agregados (nível de design)", fs=22, negrito=True)
    q.texto(20, 48, 1350, 22, "Um agregado referencia outro somente pelo ID. Eventos seguem o "
            "contrato com EventId, EventType, EventVersion, AggregateId, AggregateName, OccurredAt, "
            "CorrelationId e Payload.", fs=13)
    caixas = {}
    for i, a in enumerate(modelo.AGREGADOS):
        x = 30 + i * col
        caixas[a["classe"]] = q.forma("agregado", x, 90, 320, 44, f"{a['nome']}  \u00abraiz\u00bb", fs=17)
        q.forma("nota", x, 140, 320, 170, "Estado", a["estado"], fs=14, topo=True,
                alinhamento="esquerda")
        q.forma("comando", x, 316, 320, 184, "Comportamentos", a["comportamentos"], fs=14, topo=True,
                alinhamento="esquerda")
        q.forma("politica", x, 506, 320, 108, "Invariantes", a["invariantes"], fs=14, topo=True,
                alinhamento="esquerda")
        q.forma("evento", x, 620, 320, 184, "Eventos", a["eventos"], fs=14, topo=True,
                alinhamento="esquerda")
    q.forma("contexto", 375, 838, 665, 92, "Serviço de domínio: PoliticaDePreco",
            ["PrecoVigente(jogo, promoções, instante): aplica o maior desconto vigente, sem somar (R7)"],
            fs=15)
    q.forma("nota", 1065, 838, 330, 150, "Portas (interfaces)",
            ["IUsuarioRepository, IJogoRepository", "IPromocaoRepository, IBibliotecaRepository",
             "ISenhaHasher, IPublicadorDeEventos", "TimeProvider (instante testável)"], fs=14, topo=True,
            alinhamento="esquerda")
    q.legenda(30, 1010, itens=[("agregado", "Raiz do agregado"), ("comando", "Comportamentos"),
                              ("politica", "Invariantes"), ("evento", "Eventos de domínio"),
                              ("contexto", "Serviço de domínio"), ("nota", "Estado e portas")],
              por_linha=6, largura=220)
    return q


def conferir_consistencia():
    """Todo evento dos fluxos está no quadro geral e nos agregados, e vice-versa."""
    def sem_parenteses(nome):
        return nome.split(" (")[0]

    nos_fluxos = {sem_parenteses(p["evento"]) for f in modelo.FLUXOS for p in f["passos"] if p["evento"]}
    no_tempo = {nome for _, eventos in modelo.LINHA_DO_TEMPO for _, nome, _ in eventos}
    if nos_fluxos != no_tempo:
        raise SystemExit(f"Eventos divergentes. Só nos fluxos: {sorted(nos_fluxos - no_tempo)}; "
                         f"só no quadro geral: {sorted(no_tempo - nos_fluxos)}")
    nos_agregados = sum(len(a["eventos"]) for a in modelo.AGREGADOS)
    if nos_agregados != len(no_tempo):
        raise SystemExit(f"Agregados listam {nos_agregados} eventos; o quadro geral tem {len(no_tempo)}.")
    citados = {h for f in modelo.FLUXOS for p in f["passos"] for h in p["hotspots"]}
    no_geral = {h for _, _, codigos in modelo.HOTSPOTS_NO_TEMPO for h in codigos}
    if citados != set(modelo.HOTSPOTS) or no_geral != set(modelo.HOTSPOTS):
        raise SystemExit("Há hotspot sem quadro de fluxo ou ausente do quadro geral.")
    print(f"Consistência ok: {len(no_tempo)} eventos, {len(modelo.HOTSPOTS)} hotspots")


def quadro_historia(historia):
    topo, altura_da_frase = 100, 86
    rodape = topo + altura_da_frase * len(historia["frases"])
    q = Quadro(historia["arquivo"], 1520, rodape + 70)
    q.texto(20, 14, 1100, 30, historia["titulo"], fs=22, negrito=True)
    q.texto(20, 48, 1450, 22, historia["subtitulo"] + " Cada linha é uma frase, na ordem dos números: "
            "quem faz o quê, com o quê e para quem.", fs=13)
    atores = historia["atores"]
    for numero, (ator, atividade, objeto, preposicao, destino, regra) in enumerate(historia["frases"], 1):
        y = topo + (numero - 1) * altura_da_frase
        origem = q.forma(atores[ator], 30, y, 200, 58, ator, fs=14)
        trabalho = q.forma("documento", 470, y, 290, 58, objeto, fs=13, negrito=False)
        chegada = q.forma(atores[destino], 930, y, 200, 58, destino, fs=14)
        q.seta(origem, trabalho, f"{numero}. {atividade}")
        q.seta(trabalho, chegada, preposicao)
        q.texto(1160, y + 6, 340, 46, regra, fs=12)
    q.legenda(30, rodape + 14, itens=[("pessoa", "Ator: pessoa"), ("sistema", "Ator: sistema"),
                                      ("documento", "Objeto de trabalho")], por_linha=3, largura=220)
    return q


def todos_os_quadros():
    conferir_consistencia()
    fluxos = [quadro_fluxo(f) for f in modelo.FLUXOS]
    historias = [quadro_historia(h) for h in modelo.HISTORIAS]
    quadros = [quadro_big_picture(), *fluxos, quadro_contexto(), quadro_agregados(), *historias,
               quadro_camadas()]
    return sorted(quadros, key=lambda q: q.arquivo)


# --------------------------------------------------------------- renderização --

def ancora(origem, destino):
    """Pontos de saída e chegada na borda das duas formas."""
    ocx, ocy = origem["x"] + origem["w"] / 2, origem["y"] + origem["h"] / 2
    dcx, dcy = destino["x"] + destino["w"] / 2, destino["y"] + destino["h"] / 2

    def borda(f, cx, cy, ax, ay):
        dx, dy = ax - cx, ay - cy
        if dx == 0 and dy == 0:
            return cx, cy
        escala = min((f["w"] / 2) / abs(dx) if dx else float("inf"),
                     (f["h"] / 2) / abs(dy) if dy else float("inf"))
        return cx + dx * escala, cy + dy * escala

    return borda(origem, ocx, ocy, dcx, dcy), borda(destino, dcx, dcy, ocx, ocy)


def folha_svg(f, fundo, borda):
    """Folha com o canto dobrado: o objeto de trabalho do Domain Storytelling."""
    x, y, w, h = f["x"], f["y"], f["w"], f["h"]
    d = min(14, w / 3, h / 3)
    return (f'<path d="M{x},{y} H{x + w - d} L{x + w},{y + d} V{y + h} H{x} Z" fill="{fundo}" '
            f'stroke="{borda}" stroke-width="1.4"/>'
            f'<path d="M{x + w - d},{y} V{y + d} H{x + w}" fill="none" stroke="{borda}" stroke-width="1.4"/>')


def icone_svg(f):
    cx, cy = f["x"] + LARGURA_DO_ICONE / 2 + 4, f["y"] + f["h"] / 2
    traco = 'fill="none" stroke="#37474F" stroke-width="1.8"'
    if f["tipo"] == "pessoa":
        return (f'<circle cx="{cx}" cy="{cy - 11}" r="5.5" {traco}/>'
                f'<path d="M{cx},{cy - 5.5} V{cy + 7} M{cx - 9},{cy - 1} H{cx + 9} '
                f'M{cx},{cy + 7} L{cx - 7},{cy + 18} M{cx},{cy + 7} L{cx + 7},{cy + 18}" {traco}/>')
    return (f'<rect x="{cx - 12}" y="{cy - 11}" width="24" height="17" rx="2" {traco}/>'
            f'<path d="M{cx},{cy + 6} V{cy + 12} M{cx - 8},{cy + 12} H{cx + 8}" {traco}/>')


def para_svg(q):
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{q.largura}" height="{q.altura}" '
         f'viewBox="0 0 {q.largura} {q.altura}" font-family="Segoe UI, Arial, sans-serif">',
         '<defs><marker id="ponta" markerWidth="10" markerHeight="10" refX="8" refY="4" orient="auto">'
         '<path d="M0,0 L9,4 L0,8 z" fill="#455A64"/></marker></defs>',
         f'<rect width="{q.largura}" height="{q.altura}" fill="#FFFFFF"/>']
    for f in q.formas:
        fundo, borda, cor_texto = CORES[f["tipo"]]
        if f["tipo"] == "documento":
            s.append(folha_svg(f, fundo, borda))
        elif f["tipo"] != "texto":
            traco = ' stroke-dasharray="6 4"' if f["tracejado"] else ""
            espessura = 4 if f["destaque"] else 1.4
            s.append(f'<rect x="{f["x"]}" y="{f["y"]}" width="{f["w"]}" height="{f["h"]}" rx="4" '
                     f'fill="{fundo}" stroke="{borda}" stroke-width="{espessura}"{traco}/>')
        # Atores com nome levam um ícone à esquerda; na legenda, sem nome, só a cor.
        icone = f["tipo"] in ("pessoa", "sistema") and bool(f["titulo"])
        if icone:
            s.append(icone_svg(f))
        linhas = layout_texto(f)
        if not linhas:
            continue
        alturas = [fs * 1.28 for _, fs, _ in linhas]
        total = sum(alturas)
        if total > f["h"] + 1 and f["tipo"] != "texto":
            print(f"AVISO {q.arquivo}: texto não cabe em '{f['titulo']}' ({total:.0f} > {f['h']})")
        y = f["y"] + (8 if f["topo"] else max(0, (f["h"] - total) / 2))
        for (texto, fs, negrito), alt in zip(linhas, alturas):
            if f["alinhamento"] == "esquerda":
                x, ancoragem = f["x"] + (0 if f["tipo"] == "texto" else 12), "start"
            else:
                recuo = LARGURA_DO_ICONE if icone else 0
                x, ancoragem = f["x"] + recuo + (f["w"] - recuo) / 2, "middle"
            peso = ' font-weight="700"' if negrito else ""
            s.append(f'<text x="{x}" y="{y + fs:.1f}" font-size="{fs}" text-anchor="{ancoragem}" '
                     f'fill="{cor_texto}"{peso}>{escape(texto)}</text>')
            y += alt
    rotulos = []
    for seta in q.setas:
        (x1, y1), (x2, y2) = ancora(q.por_id(seta["origem"]), q.por_id(seta["destino"]))
        traco = ' stroke-dasharray="6 4"' if seta["tracejada"] else ""
        s.append(f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="#455A64" '
                 f'stroke-width="1.8" marker-end="url(#ponta)"{traco}/>')
        if seta["rotulo"]:
            rotulos.append(((x1 + x2) / 2, (y1 + y2) / 2, seta["rotulo"]))
    for x, y, texto in rotulos:
        partes = textwrap.wrap(texto, 34)
        largura = max(len(p) for p in partes) * 6.8 + 14
        altura = len(partes) * 16 + 8
        s.append(f'<rect x="{x - largura / 2:.1f}" y="{y - altura / 2:.1f}" width="{largura:.1f}" '
                 f'height="{altura}" fill="#FFFFFF" stroke="#B0BEC5"/>')
        for i, p in enumerate(partes):
            s.append(f'<text x="{x:.1f}" y="{y - altura / 2 + 16 + i * 16:.1f}" font-size="12" '
                     f'text-anchor="middle" fill="#263238">{escape(p)}</text>')
    s.append("</svg>")
    return "\n".join(s) + "\n"


def para_drawio(quadros):
    paginas = []
    for n, q in enumerate(quadros, 1):
        celulas = ['<mxCell id="0"/>', '<mxCell id="1" parent="0"/>']
        for f in q.formas:
            fundo, borda, cor_texto = CORES[f["tipo"]]
            partes = []
            if f["titulo"]:
                titulo = html.escape(f["titulo"])
                partes.append(f"<b>{titulo}</b>" if f["negrito"] else titulo)
            partes += [f'<span style="font-size: {f["fs"] - 2}px">{html.escape(t)}</span>'
                       for t in f["linhas"]]
            alinhar = "left" if f["alinhamento"] == "esquerda" else "center"
            estilo = (f"whiteSpace=wrap;html=1;fillColor={fundo};strokeColor={borda};"
                      f"fontColor={cor_texto};fontSize={f['fs']};align={alinhar};"
                      f"verticalAlign={'top' if f['topo'] else 'middle'};spacing=6;")
            if f["tipo"] == "texto":
                estilo = "text;" + estilo + "spacing=0;"
            if f["tipo"] == "documento":
                estilo = "shape=note;size=14;" + estilo
            if f["tracejado"]:
                estilo += "dashed=1;"
            if f["destaque"]:
                estilo += "strokeWidth=4;"
            celulas.append(
                f'<mxCell id="{f["id"]}" value={quoteattr("<br>".join(partes))} style="{estilo}" '
                f'vertex="1" parent="1"><mxGeometry x="{f["x"]}" y="{f["y"]}" width="{f["w"]}" '
                f'height="{f["h"]}" as="geometry"/></mxCell>')
        for i, seta in enumerate(q.setas, 1):
            estilo = "endArrow=classic;html=1;strokeColor=#455A64;fontSize=11;labelBackgroundColor=#FFFFFF;"
            if seta["tracejada"]:
                estilo += "dashed=1;"
            celulas.append(
                f'<mxCell id="e{i}" value={quoteattr(html.escape(seta["rotulo"]))} style="{estilo}" '
                f'edge="1" parent="1" source="{seta["origem"]}" target="{seta["destino"]}">'
                f'<mxGeometry relative="1" as="geometry"/></mxCell>')
        paginas.append(
            f'<diagram id="p{n}" name={quoteattr(q.arquivo)}><mxGraphModel dx="1200" dy="800" grid="1" '
            f'gridSize="10" page="0" pageWidth="{q.largura}" pageHeight="{q.altura}"><root>'
            + "".join(celulas) + "</root></mxGraphModel></diagram>")
    return '<mxfile host="gerar_diagramas.py">\n' + "\n".join(paginas) + "\n</mxfile>\n"


def esperar_arquivo(caminho, limite=60):
    """O msedge.exe devolve o controle antes de terminar de gravar a captura."""
    anterior, fim = -1, time.monotonic() + limite
    while time.monotonic() < fim:
        tamanho = caminho.stat().st_size if caminho.exists() else -1
        if tamanho > 0 and tamanho == anterior:
            return True
        anterior = tamanho
        time.sleep(0.4)
    return False


def renderizar_png(quadros):
    edge = next((p for p in EDGE if p.exists()), None)
    if edge is None:
        raise SystemExit("Microsoft Edge não encontrado; os SVGs foram gerados.")
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as perfil:
        for q in quadros:
            svg = SAIDA / f"{q.arquivo}.svg"
            png = SAIDA / f"{q.arquivo}.png"
            png.unlink(missing_ok=True)
            subprocess.run(
                [str(edge), "--headless=new", "--disable-gpu", "--hide-scrollbars",
                 "--force-device-scale-factor=1", f"--user-data-dir={perfil}",
                 f"--window-size={q.largura},{q.altura}", f"--screenshot={png}", svg.as_uri()],
                check=True, timeout=90, capture_output=True)
            if not esperar_arquivo(png):
                raise SystemExit(f"PNG não gerado: {png.name}")
            print(f"PNG {png.name} ({png.stat().st_size // 1024} KB)")


def main():
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("--png", action="store_true", help="renderiza PNGs com o Edge")
    opcoes = args.parse_args()
    SAIDA.mkdir(parents=True, exist_ok=True)
    quadros = todos_os_quadros()
    for q in quadros:
        (SAIDA / f"{q.arquivo}.svg").write_text(para_svg(q), encoding="utf-8", newline="\n")
    (SAIDA / "fcg-fase1.drawio").write_text(para_drawio(quadros), encoding="utf-8", newline="\n")
    print(f"{len(quadros)} quadros gerados em {SAIDA.relative_to(RAIZ).as_posix()}")
    if opcoes.png:
        renderizar_png(quadros)


if __name__ == "__main__":
    main()
