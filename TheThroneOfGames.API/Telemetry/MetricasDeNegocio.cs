using Prometheus;
using TheThroneOfGames.Application.Abstractions;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.API.Telemetry;

/// <summary>Métricas de negócio expostas em /metrics.</summary>
public static class MetricasDeNegocio
{
    public static readonly Counter EventosDeDominio = Metrics.CreateCounter(
        "fcg_domain_events_total", "Eventos de domínio publicados, por tipo.", "event_type");

    public static readonly Counter LoginsRecusados = Metrics.CreateCounter(
        "fcg_login_failures_total", "Tentativas de login recusadas.");
}

/// <summary>Conta cada evento e o repassa ao publicador seguinte.</summary>
public sealed class PublicadorComMetricas(IPublicadorDeEventos destino) : IPublicadorDeEventos
{
    public Task PublicarAsync(IReadOnlyList<DomainEvent> eventos, CancellationToken ct = default)
    {
        foreach (var evento in eventos)
            MetricasDeNegocio.EventosDeDominio.WithLabels(evento.EventType).Inc();

        return destino.PublicarAsync(eventos, ct);
    }
}
