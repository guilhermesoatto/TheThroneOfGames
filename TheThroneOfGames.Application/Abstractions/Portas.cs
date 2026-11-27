using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Application.Abstractions;

/// <summary>Saída dos eventos de domínio. A infraestrutura decide para onde vão.</summary>
public interface IPublicadorDeEventos
{
    Task PublicarAsync(IReadOnlyList<DomainEvent> eventos, CancellationToken ct = default);
}

/// <summary>ID que liga os eventos e os logs à requisição que os originou.</summary>
public interface IContextoDeCorrelacao
{
    string CorrelationId { get; }
}

public static class PublicacaoDeEventos
{
    /// <summary>Publica o que o agregado registrou. Deve ser chamado depois de gravar.</summary>
    public static Task PublicarEventosDeAsync(this IPublicadorDeEventos publicador, AggregateRoot agregado,
        CancellationToken ct = default) => publicador.PublicarAsync(agregado.RetirarEventos(), ct);
}
