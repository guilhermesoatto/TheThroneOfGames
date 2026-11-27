using TheThroneOfGames.Domain.Catalogo;

namespace TheThroneOfGames.Domain.Tests.Catalogo;

/// <summary>Dados de teste do catálogo.</summary>
internal static class CenarioDoCatalogo
{
    public static readonly DateTimeOffset Agora = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    public static DadosDoJogo DadosDeJogo(string nome = "Cavaleiros do Código", string genero = "RPG",
        string? fornecedor = "Estúdio Aurora", decimal preco = 100m) =>
        new(nome, genero, fornecedor, Descricao: null, preco);

    public static Jogo NovoJogo(string nome = "Cavaleiros do Código", string genero = "RPG",
        string? fornecedor = "Estúdio Aurora", decimal preco = 100m) =>
        Jogo.Cadastrar(DadosDeJogo(nome, genero, fornecedor, preco), Agora).Value;

    public static DadosDaPromocao DadosDePromocao(int desconto = 20, DateTimeOffset? inicio = null,
        DateTimeOffset? fim = null, string[]? categorias = null, string[]? fornecedores = null, Guid[]? jogos = null)
    {
        var semAlvo = categorias is null && fornecedores is null && jogos is null;
        return new DadosDaPromocao("Semana do RPG", Descricao: null, desconto,
            inicio ?? Agora.AddDays(-1), fim ?? Agora.AddDays(1),
            semAlvo ? ["RPG"] : categorias, fornecedores, jogos);
    }

    public static Promocao NovaPromocao(int desconto = 20, DateTimeOffset? inicio = null, DateTimeOffset? fim = null,
        string[]? categorias = null, string[]? fornecedores = null, Guid[]? jogos = null) =>
        Promocao.Criar(DadosDePromocao(desconto, inicio, fim, categorias, fornecedores, jogos), Agora).Value;
}
