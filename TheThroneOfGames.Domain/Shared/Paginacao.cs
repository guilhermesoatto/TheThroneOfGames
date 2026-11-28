namespace TheThroneOfGames.Domain.Shared;

/// <summary>Pedido de uma página, dentro dos limites aceitos.</summary>
public sealed record Paginacao
{
    public const int TamanhoPadrao = 20;
    public const int TamanhoMaximo = 100;

    private Paginacao(int numero, int tamanho)
    {
        Numero = numero;
        Tamanho = tamanho;
    }

    public int Numero { get; }
    public int Tamanho { get; }
    public int Anteriores => (Numero - 1) * Tamanho;

    public static Result<Paginacao> Criar(int numero, int tamanho)
    {
        // o teto de página evita estouro ao calcular quantos itens pular
        if (numero < 1 || numero > int.MaxValue / TamanhoMaximo)
            return new ValidationError("paginacao.pagina_invalida", "O número da página começa em 1.");

        return tamanho is >= 1 and <= TamanhoMaximo
            ? new Paginacao(numero, tamanho)
            : new ValidationError("paginacao.tamanho_invalido",
                $"O tamanho da página deve ficar entre 1 e {TamanhoMaximo}.");
    }
}

public sealed record Pagina<T>(IReadOnlyList<T> Itens, Paginacao Paginacao, int TotalDeItens)
{
    public int TotalDePaginas => (TotalDeItens + Paginacao.Tamanho - 1) / Paginacao.Tamanho;

    public Pagina<TDestino> Converter<TDestino>(Func<T, TDestino> conversao) =>
        new(Itens.Select(conversao).ToList(), Paginacao, TotalDeItens);
}
