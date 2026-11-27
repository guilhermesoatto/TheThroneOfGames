using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Catalogo;

public sealed record DadosDaPromocao(
    string? Titulo,
    string? Descricao,
    int DescontoPercentual,
    DateTimeOffset Inicio,
    DateTimeOffset Fim,
    IReadOnlyList<string>? Categorias,
    IReadOnlyList<string>? Fornecedores,
    IReadOnlyList<Guid>? JogoIds);

public sealed class Promocao : AggregateRoot
{
    public const int TamanhoMaximoDoTitulo = 100;
    public const int TamanhoMaximoDaDescricao = 500;

    public static readonly NotFoundError NaoEncontrada =
        new("promocao.nao_encontrada", "Promoção não encontrada.");

    private Promocao() { }

    public string Titulo { get; private set; } = null!;
    public string? Descricao { get; private set; }
    public Desconto Desconto { get; private set; } = null!;
    public DateTimeOffset InicioEm { get; private set; }
    public DateTimeOffset FimEm { get; private set; }

    /// <summary>Preenchido quando o Administrador encerra a promoção, que nunca é apagada (R16).</summary>
    public DateTimeOffset? EncerradaEm { get; private set; }

    // Privadas: só se leem por meio do Alvo, em cópias que não alteram a promoção.
    private List<string> Categorias { get; set; } = [];
    private List<string> Fornecedores { get; set; } = [];
    private List<Guid> JogoIds { get; set; } = [];

    public PeriodoDeVigencia Vigencia => PeriodoDeVigencia.Restaurar(InicioEm, FimEm);

    public AlvoDaPromocao Alvo =>
        AlvoDaPromocao.Restaurar(Categorias.AsReadOnly(), Fornecedores.AsReadOnly(), JogoIds.AsReadOnly());

    public static Result<Promocao> Criar(DadosDaPromocao dados, DateTimeOffset agora)
    {
        var validacao = Validar(dados);
        if (validacao.IsFailure) return validacao.Error;

        var promocao = new Promocao { Id = Guid.NewGuid() };
        promocao.Aplicar(validacao.Value);
        promocao.Registrar(new PromocaoCriadaEvent(promocao.Id, agora));
        return promocao;
    }

    public Result<Unit> Alterar(DadosDaPromocao dados, DateTimeOffset agora)
    {
        // Alterar uma promoção encerrada desfaria a exclusão.
        if (EncerradaEm is not null)
            return new ConflictError("promocao.encerrada", "A promoção foi encerrada e não pode ser alterada.");

        var validacao = Validar(dados);
        if (validacao.IsFailure) return validacao.Error;

        Aplicar(validacao.Value);
        Registrar(new PromocaoAlteradaEvent(Id, agora));
        return Result.Ok();
    }

    public Result<Unit> Encerrar(DateTimeOffset agora)
    {
        if (EncerradaEm is not null || Vigencia.JaTerminou(agora))
            return new ConflictError("promocao.ja_encerrada", "A promoção já está encerrada.");

        EncerradaEm = agora.ToUniversalTime();
        Registrar(new PromocaoEncerradaEvent(Id, agora));
        return Result.Ok();
    }

    public bool EstaVigente(DateTimeOffset instante) => EncerradaEm is null && Vigencia.Contem(instante);

    public bool Abrange(Jogo jogo) => Alvo.Abrange(jogo);

    private sealed record DadosValidados(string Titulo, string? Descricao, Desconto Desconto,
        PeriodoDeVigencia Vigencia, AlvoDaPromocao Alvo);

    private static Result<DadosValidados> Validar(DadosDaPromocao dados)
    {
        var titulo = Texto.Obrigatorio(dados.Titulo, TamanhoMaximoDoTitulo, "promocao.titulo", "O título");
        if (titulo.IsFailure) return titulo.Error;

        var descricao = Texto.Opcional(dados.Descricao, TamanhoMaximoDaDescricao, "promocao.descricao", "A descrição");
        if (descricao.IsFailure) return descricao.Error;

        var desconto = Desconto.Criar(dados.DescontoPercentual);
        if (desconto.IsFailure) return desconto.Error;

        var vigencia = PeriodoDeVigencia.Criar(dados.Inicio, dados.Fim);
        if (vigencia.IsFailure) return vigencia.Error;

        var alvo = AlvoDaPromocao.Criar(dados.Categorias, dados.Fornecedores, dados.JogoIds);
        if (alvo.IsFailure) return alvo.Error;

        return new DadosValidados(titulo.Value, descricao.Value, desconto.Value, vigencia.Value, alvo.Value);
    }

    private void Aplicar(DadosValidados dados)
    {
        Titulo = dados.Titulo;
        Descricao = dados.Descricao;
        Desconto = dados.Desconto;
        InicioEm = dados.Vigencia.Inicio;
        FimEm = dados.Vigencia.Fim;
        Categorias = [.. dados.Alvo.Categorias];
        Fornecedores = [.. dados.Alvo.Fornecedores];
        JogoIds = [.. dados.Alvo.JogoIds];
    }
}
