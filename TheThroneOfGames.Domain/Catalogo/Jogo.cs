using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Catalogo;

/// <summary>Dados informados pelo Administrador. A disponibilidade não faz parte deles (R17).</summary>
public sealed record DadosDoJogo(string? Nome, string? Genero, string? Fornecedor, string? Descricao, decimal Preco);

public sealed class Jogo : AggregateRoot
{
    public const int TamanhoMaximoDoNome = 100;
    public const int TamanhoMaximoDoGenero = 50;
    public const int TamanhoMaximoDoFornecedor = 100;
    public const int TamanhoMaximoDaDescricao = 2000;

    public static readonly NotFoundError NaoEncontrado = new("jogo.nao_encontrado", "Jogo não encontrado.");

    public static readonly ConflictError NomeEmUso =
        new("jogo.nome_em_uso", "Já existe um jogo com este nome.");

    private Jogo() { }

    public string Nome { get; private set; } = null!;

    /// <summary>Também é a categoria usada como alvo de promoção.</summary>
    public string Genero { get; private set; } = null!;

    public string? Fornecedor { get; private set; }
    public string? Descricao { get; private set; }
    public Preco Preco { get; private set; } = null!;
    public bool Disponivel { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime? AtualizadoEm { get; private set; }

    public static Result<Jogo> Cadastrar(DadosDoJogo dados, DateTimeOffset agora)
    {
        var validacao = Validar(dados);
        if (validacao.IsFailure) return validacao.Error;

        var jogo = new Jogo { Id = Guid.NewGuid(), Disponivel = true, CriadoEm = agora.UtcDateTime };
        jogo.Aplicar(validacao.Value);
        jogo.Registrar(new JogoCadastradoEvent(jogo.Id, agora));
        return jogo;
    }

    /// <summary>Altera os dados sem mexer na disponibilidade (R17). Preços já pagos não mudam (R3).</summary>
    public Result<Unit> Atualizar(DadosDoJogo dados, DateTimeOffset agora)
    {
        var validacao = Validar(dados);
        if (validacao.IsFailure) return validacao.Error;

        Aplicar(validacao.Value);
        AtualizadoEm = agora.UtcDateTime;
        Registrar(new JogoAtualizadoEvent(Id, agora));
        return Result.Ok();
    }

    /// <summary>É o "excluir" do Administrador: o jogo sai do catálogo e nada é apagado (R5).</summary>
    public void Indisponibilizar(DateTimeOffset agora)
    {
        if (!Disponivel) return;

        Disponivel = false;
        AtualizadoEm = agora.UtcDateTime;
        Registrar(new JogoIndisponibilizadoEvent(Id, agora));
    }

    public void Disponibilizar(DateTimeOffset agora)
    {
        if (Disponivel) return;

        Disponivel = true;
        AtualizadoEm = agora.UtcDateTime;
        Registrar(new JogoDisponibilizadoEvent(Id, agora));
    }

    private sealed record DadosValidados(string Nome, string Genero, string? Fornecedor, string? Descricao, Preco Preco);

    private static Result<DadosValidados> Validar(DadosDoJogo dados)
    {
        var nome = Texto.Obrigatorio(dados.Nome, TamanhoMaximoDoNome, "jogo.nome", "O nome do jogo");
        if (nome.IsFailure) return nome.Error;

        var genero = Texto.Obrigatorio(dados.Genero, TamanhoMaximoDoGenero, "jogo.genero", "O gênero");
        if (genero.IsFailure) return genero.Error;

        var fornecedor = Texto.Opcional(dados.Fornecedor, TamanhoMaximoDoFornecedor, "jogo.fornecedor", "O fornecedor");
        if (fornecedor.IsFailure) return fornecedor.Error;

        var descricao = Texto.Opcional(dados.Descricao, TamanhoMaximoDaDescricao, "jogo.descricao", "A descrição");
        if (descricao.IsFailure) return descricao.Error;

        var preco = Preco.Criar(dados.Preco);
        if (preco.IsFailure) return preco.Error;

        return new DadosValidados(nome.Value, genero.Value, fornecedor.Value, descricao.Value, preco.Value);
    }

    private void Aplicar(DadosValidados dados)
    {
        Nome = dados.Nome;
        Genero = dados.Genero;
        Fornecedor = dados.Fornecedor;
        Descricao = dados.Descricao;
        Preco = dados.Preco;
    }
}
