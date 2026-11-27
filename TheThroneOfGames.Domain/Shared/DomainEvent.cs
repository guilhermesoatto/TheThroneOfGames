namespace TheThroneOfGames.Domain.Shared;

/// <summary>
/// Contrato dos eventos de domínio (docs/ai/architecture.md). O <see cref="Payload"/> não leva
/// dados pessoais, porque eventos vão para o log.
/// </summary>
public abstract record DomainEvent
{
    private static readonly IReadOnlyDictionary<string, object> SemDados = new Dictionary<string, object>();

    protected DomainEvent(string eventType, string aggregateName, Guid aggregateId, DateTimeOffset occurredAt,
        IReadOnlyDictionary<string, object>? payload = null)
    {
        EventType = eventType;
        AggregateName = aggregateName;
        AggregateId = aggregateId;
        OccurredAt = occurredAt;
        Payload = payload ?? SemDados;
    }

    public Guid EventId { get; init; } = Guid.NewGuid();
    public string EventType { get; init; }
    public int EventVersion { get; init; } = 1;
    public Guid AggregateId { get; init; }
    public string AggregateName { get; init; }
    public DateTimeOffset OccurredAt { get; init; }

    /// <summary>Preenchido na publicação com o ID da requisição que originou o evento.</summary>
    public string CorrelationId { get; init; } = string.Empty;

    public IReadOnlyDictionary<string, object> Payload { get; init; }
}
