using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using TheThroneOfGames.Application.Abstractions;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Infrastructure.Events;

// O MongoDB guarda uma cópia dos eventos de domínio, para consultar o histórico de um agregado.
// O SQL Server continua sendo a fonte dos dados, e a cópia é de melhor esforço: a requisição não
// espera pelo Mongo, e um evento que não puder ser gravado continua no log estruturado.

/// <summary>Onde gravar. Sem connection string, a cópia no Mongo fica desligada.</summary>
public sealed record OpcoesDoMongo(string ConnectionString, string Banco)
{
    public const string BancoPadrao = "fcg";

    public static OpcoesDoMongo? De(string? connectionString, string? banco) =>
        string.IsNullOrWhiteSpace(connectionString)
            ? null
            : new OpcoesDoMongo(connectionString, string.IsNullOrWhiteSpace(banco) ? BancoPadrao : banco);
}

/// <summary>Eventos que aguardam gravação. Com a fila cheia, os novos são descartados com um aviso.</summary>
public sealed class FilaDeEventos(ILogger<FilaDeEventos> logger)
{
    private const int Capacidade = 10_000;

    private readonly Channel<DomainEvent> _canal = Channel.CreateBounded<DomainEvent>(
        new BoundedChannelOptions(Capacidade) { SingleReader = true });

    public void Enfileirar(DomainEvent evento)
    {
        if (!_canal.Writer.TryWrite(evento))
        {
            logger.LogWarning("Evento {EventType} {EventId} fora do MongoDB: a fila de gravação está cheia",
                evento.EventType, evento.EventId);
        }
    }

    public IAsyncEnumerable<DomainEvent> LerAsync() => _canal.Reader.ReadAllAsync();

    /// <summary>Não aceita mais eventos; a leitura termina depois do último.</summary>
    public void Encerrar() => _canal.Writer.TryComplete();
}

/// <summary>Põe cada evento na fila do Mongo e o repassa ao publicador seguinte.</summary>
public sealed class PublicadorParaOMongo(
    IPublicadorDeEventos destino,
    FilaDeEventos fila,
    IContextoDeCorrelacao correlacao) : IPublicadorDeEventos
{
    public Task PublicarAsync(IReadOnlyList<DomainEvent> eventos, CancellationToken ct = default)
    {
        // O ID é lido agora: na gravação, a requisição já terminou.
        foreach (var evento in eventos)
            fila.Enfileirar(evento with { CorrelationId = correlacao.CorrelationId });

        return destino.PublicarAsync(eventos, ct);
    }
}

/// <summary>A coleção <c>eventos_de_dominio</c>: um documento por evento.</summary>
public sealed class ArmazemDeEventosNoMongo(OpcoesDoMongo opcoes)
{
    public const string Colecao = "eventos_de_dominio";

    private readonly IMongoCollection<BsonDocument> _eventos =
        new MongoClient(opcoes.ConnectionString).GetDatabase(opcoes.Banco).GetCollection<BsonDocument>(Colecao);

    private bool _comIndices;

    public async Task GravarAsync(DomainEvent evento, CancellationToken ct)
    {
        await GarantirIndicesAsync(ct);
        await _eventos.InsertOneAsync(ParaDocumento(evento), cancellationToken: ct);
    }

    // Histórico de um agregado e busca por tipo de evento.
    private async Task GarantirIndicesAsync(CancellationToken ct)
    {
        if (_comIndices) return;

        var chaves = Builders<BsonDocument>.IndexKeys;
        await _eventos.Indexes.CreateManyAsync(
        [
            new CreateIndexModel<BsonDocument>(chaves.Ascending("aggregateId").Ascending("occurredAt")),
            new CreateIndexModel<BsonDocument>(chaves.Ascending("eventType"))
        ], ct);
        _comIndices = true;
    }

    // Os identificadores vão como texto, para ficarem legíveis no mongosh.
    private static BsonDocument ParaDocumento(DomainEvent evento) => new()
    {
        { "_id", evento.EventId.ToString() },
        { "eventType", evento.EventType },
        { "eventVersion", evento.EventVersion },
        { "aggregateName", evento.AggregateName },
        { "aggregateId", evento.AggregateId.ToString() },
        { "occurredAt", new BsonDateTime(evento.OccurredAt.UtcDateTime) },
        { "correlationId", evento.CorrelationId },
        { "payload", new BsonDocument(evento.Payload.Select(par => new BsonElement(par.Key, Valor(par.Value)))) }
    };

    private static BsonValue Valor(object? valor) => valor switch
    {
        null => BsonNull.Value,
        Guid id => id.ToString(),
        DateTimeOffset data => new BsonDateTime(data.UtcDateTime),
        _ => BsonValue.Create(valor)
    };
}
