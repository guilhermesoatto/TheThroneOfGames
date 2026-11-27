using Microsoft.Extensions.Logging;
using TheThroneOfGames.Application.Abstractions;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Infrastructure.Events;

/// <summary>Registra cada evento de domínio no log estruturado, com o ID da requisição.</summary>
public sealed class PublicadorDeEventosEmLog(
    ILogger<PublicadorDeEventosEmLog> logger,
    IContextoDeCorrelacao correlacao) : IPublicadorDeEventos
{
    public Task PublicarAsync(IReadOnlyList<DomainEvent> eventos, CancellationToken ct = default)
    {
        foreach (var registrado in eventos)
        {
            var evento = registrado with { CorrelationId = correlacao.CorrelationId };
            logger.LogInformation(
                "Evento de domínio {EventType} v{EventVersion} | {AggregateName} {AggregateId} | " +
                "EventId={EventId} | OccurredAt={OccurredAt:O} | CorrelationId={CorrelationId} | Payload={@Payload}",
                evento.EventType, evento.EventVersion, evento.AggregateName, evento.AggregateId,
                evento.EventId, evento.OccurredAt, evento.CorrelationId, evento.Payload);
        }

        return Task.CompletedTask;
    }
}
