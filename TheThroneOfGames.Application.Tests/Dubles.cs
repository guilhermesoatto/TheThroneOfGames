using TheThroneOfGames.Application.Abstractions;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Application.Tests;

/// <summary>Relógio parado, para os testes não dependerem da hora.</summary>
internal sealed class RelogioFixo : TimeProvider
{
    public static readonly DateTimeOffset Agora = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Agora;
}

internal sealed class HasherDeTeste : ISenhaHasher
{
    public string Gerar(Senha senha) => "hash:" + senha.Valor;

    public bool Verificar(string hash, string senhaInformada) => hash == "hash:" + senhaInformada;
}

internal sealed class EventosPublicados : IPublicadorDeEventos
{
    private readonly List<DomainEvent> _eventos = [];

    public IReadOnlyList<string> Tipos => _eventos.Select(e => e.EventType).ToList();

    public Task PublicarAsync(IReadOnlyList<DomainEvent> eventos, CancellationToken ct = default)
    {
        _eventos.AddRange(eventos);
        return Task.CompletedTask;
    }
}
