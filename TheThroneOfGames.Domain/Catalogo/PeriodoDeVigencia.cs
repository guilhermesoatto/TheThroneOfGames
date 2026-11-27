using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Catalogo;

/// <summary>Intervalo em UTC que inclui o início e exclui o fim (R15).</summary>
public sealed record PeriodoDeVigencia
{
    private PeriodoDeVigencia(DateTimeOffset inicio, DateTimeOffset fim)
    {
        Inicio = inicio;
        Fim = fim;
    }

    public DateTimeOffset Inicio { get; }
    public DateTimeOffset Fim { get; }

    public static Result<PeriodoDeVigencia> Criar(DateTimeOffset inicio, DateTimeOffset fim) =>
        inicio < fim
            ? new PeriodoDeVigencia(inicio.ToUniversalTime(), fim.ToUniversalTime())
            : new ValidationError("vigencia.periodo_invalido", "O início da vigência deve ser anterior ao fim.");

    /// <summary>Reconstrói um período já validado. Uso exclusivo da persistência.</summary>
    public static PeriodoDeVigencia Restaurar(DateTimeOffset inicio, DateTimeOffset fim) => new(inicio, fim);

    public bool Contem(DateTimeOffset instante) => instante >= Inicio && instante < Fim;

    public bool JaTerminou(DateTimeOffset instante) => instante >= Fim;
}
