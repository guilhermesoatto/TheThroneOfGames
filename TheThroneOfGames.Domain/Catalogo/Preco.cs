using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Catalogo;

/// <summary>Valor em reais, de zero para cima e sem teto de negócio (R8).</summary>
public sealed record Preco
{
    // Maior valor da coluna decimal(18,2). É limite de armazenamento, não regra de negócio.
    private const decimal MaiorValorArmazenavel = 9_999_999_999_999_999.99m;

    private Preco(decimal valor) => Valor = valor;

    public decimal Valor { get; }

    public static Result<Preco> Criar(decimal valor)
    {
        if (valor < 0)
            return new ValidationError("preco.negativo", "O preço não pode ser negativo.");

        if (decimal.Round(valor, 2) != valor)
            return new ValidationError("preco.casas_decimais", "O preço aceita no máximo duas casas decimais.");

        if (valor > MaiorValorArmazenavel)
            return new ValidationError("preco.grande_demais", "O preço excede o valor que o sistema consegue armazenar.");

        return new Preco(valor);
    }

    /// <summary>Reconstrói um valor já validado. Uso exclusivo da persistência.</summary>
    public static Preco Restaurar(decimal valor) => new(valor);

    /// <summary>Arredonda ao centavo, com meio centavo para cima (R15).</summary>
    public Preco AplicarDesconto(Desconto desconto) =>
        new(Math.Round(Valor * (100 - desconto.Percentual) / 100m, 2, MidpointRounding.AwayFromZero));
}
