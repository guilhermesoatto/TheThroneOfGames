using TheThroneOfGames.Domain.Shared;
using TheThroneOfGames.Infrastructure.Events;

namespace TheThroneOfGames.API.Services;

/// <summary>Esvazia a fila de eventos em segundo plano, gravando um documento por vez no MongoDB.</summary>
public sealed class GravadorDeEventosNoMongo(
    FilaDeEventos fila,
    ArmazemDeEventosNoMongo armazem,
    ILogger<GravadorDeEventosNoMongo> logger) : BackgroundService
{
    private static readonly TimeSpan PrazoPorEvento = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Libera o início da API antes de esperar pelo primeiro evento.
        await Task.Yield();

        await foreach (var evento in fila.LerAsync())
            await GravarAsync(evento);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        // Grava o que já está na fila, dentro do prazo de encerramento da API.
        fila.Encerrar();
        return base.StopAsync(cancellationToken);
    }

    private async Task GravarAsync(DomainEvent evento)
    {
        try
        {
            using var prazo = new CancellationTokenSource(PrazoPorEvento);
            await armazem.GravarAsync(evento, prazo.Token);
        }
#pragma warning disable CA1031 // A cópia no Mongo é de melhor esforço: nenhuma falha dela derruba a API.
        catch (Exception falha)
#pragma warning restore CA1031
        {
            // Só o tipo da falha: a mensagem do driver traz detalhes do servidor.
            logger.LogWarning("Evento {EventType} {EventId} não foi gravado no MongoDB ({Falha}). Ele continua no log",
                evento.EventType, evento.EventId, falha.GetType().Name);
        }
    }
}
