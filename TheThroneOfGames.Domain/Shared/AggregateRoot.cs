namespace TheThroneOfGames.Domain.Shared;

public abstract class AggregateRoot
{
    private readonly List<DomainEvent> _eventos = [];

    public Guid Id { get; protected set; }

    /// <summary>Eventos ainda não publicados.</summary>
    public IReadOnlyList<DomainEvent> EventosPendentes => _eventos;

    /// <summary>Entrega os eventos para publicação e esvazia a lista.</summary>
    public IReadOnlyList<DomainEvent> RetirarEventos()
    {
        var eventos = _eventos.ToArray();
        _eventos.Clear();
        return eventos;
    }

    protected void Registrar(DomainEvent evento) => _eventos.Add(evento);
}
