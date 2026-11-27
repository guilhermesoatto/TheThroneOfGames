using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Catalogo;

/// <summary>Percentual inteiro de 1% a 90% (R6).</summary>
public sealed record Desconto
{
    public const int Minimo = 1;
    public const int Maximo = 90;

    private Desconto(int percentual) => Percentual = percentual;

    public int Percentual { get; }

    public static Result<Desconto> Criar(int percentual) =>
        percentual is >= Minimo and <= Maximo
            ? new Desconto(percentual)
            : new ValidationError("desconto.fora_da_faixa", $"O desconto deve ser um número inteiro de {Minimo}% a {Maximo}%.");

    /// <summary>Reconstrói um valor já validado. Uso exclusivo da persistência.</summary>
    public static Desconto Restaurar(int percentual) => new(percentual);
}
