using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Catalogo;

/// <summary>
/// Jogos alcançados por uma promoção: a união de categorias (gêneros), fornecedores e jogos
/// escolhidos (R6). Categorias e fornecedores valem também para jogos cadastrados depois.
/// </summary>
public sealed class AlvoDaPromocao
{
    private AlvoDaPromocao(IReadOnlyList<string> categorias, IReadOnlyList<string> fornecedores,
        IReadOnlyList<Guid> jogoIds)
    {
        Categorias = categorias;
        Fornecedores = fornecedores;
        JogoIds = jogoIds;
    }

    public IReadOnlyList<string> Categorias { get; }
    public IReadOnlyList<string> Fornecedores { get; }
    public IReadOnlyList<Guid> JogoIds { get; }

    public static Result<AlvoDaPromocao> Criar(IEnumerable<string>? categorias, IEnumerable<string>? fornecedores,
        IEnumerable<Guid>? jogoIds)
    {
        var categoriasLimpas = Limpar(categorias);
        var fornecedoresLimpos = Limpar(fornecedores);
        var jogos = (jogoIds ?? []).Where(id => id != Guid.Empty).Distinct().ToList();

        if (categoriasLimpas.Count + fornecedoresLimpos.Count + jogos.Count == 0)
            return new ValidationError("promocao.sem_alvo",
                "A promoção precisa de pelo menos um alvo: categoria, fornecedor ou jogo.");

        if (categoriasLimpas.Any(c => c.Length > Jogo.TamanhoMaximoDoGenero) ||
            fornecedoresLimpos.Any(f => f.Length > Jogo.TamanhoMaximoDoFornecedor))
            return new ValidationError("promocao.alvo_longo", "Há uma categoria ou um fornecedor longo demais.");

        return new AlvoDaPromocao(categoriasLimpas, fornecedoresLimpos, jogos);
    }

    /// <summary>Reconstrói um alvo já validado. Uso exclusivo da persistência.</summary>
    public static AlvoDaPromocao Restaurar(IReadOnlyList<string> categorias, IReadOnlyList<string> fornecedores,
        IReadOnlyList<Guid> jogoIds) => new(categorias, fornecedores, jogoIds);

    public bool Abrange(Jogo jogo) =>
        JogoIds.Contains(jogo.Id)
        || Categorias.Any(categoria => Texto.Iguais(categoria, jogo.Genero))
        || (jogo.Fornecedor is not null && Fornecedores.Any(f => Texto.Iguais(f, jogo.Fornecedor)));

    private static List<string> Limpar(IEnumerable<string>? textos) =>
        (textos ?? [])
            .Select(Texto.Aparar)
            .Where(texto => texto.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
}
