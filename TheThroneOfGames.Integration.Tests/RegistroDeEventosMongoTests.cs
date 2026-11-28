using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Serilog.Core;
using Serilog.Events;
using Xunit;

namespace TheThroneOfGames.Integration.Tests;

/// <summary>
/// O MongoDB guarda uma cópia dos eventos de domínio. O SQL Server continua sendo a fonte dos
/// dados, e a API não pode falhar nem ficar lenta por causa do Mongo.
/// Usa o servidor de INTEGRATION_MONGO_CONNECTION (padrão: mongodb://localhost:27017).
/// </summary>
[Collection(SqlServerCollection.Name)]
public sealed class RegistroDeEventosMongoTests(SqlServerFixture fixture) : IAsyncLifetime
{
    // Credenciais de teste: existem só nos bancos descartáveis desta suíte.
    private const string Nome = "Pessoa Registrada";
    private const string SenhaDeTeste = "M0ngo!Teste#Local";
    private const string Colecao = "eventos_de_dominio";

    private static readonly string Servidor =
        Environment.GetEnvironmentVariable("INTEGRATION_MONGO_CONNECTION") ?? "mongodb://localhost:27017";

    private readonly string _banco = $"fcg_it_{Guid.NewGuid():N}";

    private IMongoCollection<BsonDocument> Eventos =>
        new MongoClient(Servidor).GetDatabase(_banco).GetCollection<BsonDocument>(Colecao);

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        try
        {
            using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await new MongoClient(Servidor).DropDatabaseAsync(_banco, prazo.Token);
        }
        catch (Exception)
        {
            // O banco é descartável: uma falha na limpeza não invalida o teste.
        }
    }

    private WebApplicationFactory<Program> Api(string mongo, ILogEventSink? logs = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Test");
            builder.UseSetting("ConnectionStrings:DefaultConnection", fixture.ConnectionString);
            builder.UseSetting("Jwt:Key", "integration-super-secret-signing-key-32-chars-min");
            builder.UseSetting("Jwt:Issuer", "TheThroneOfGamesAPI");
            builder.UseSetting("Jwt:Audience", "TheThroneOfGamesAPIUsers");
            builder.UseSetting("Activation:ExposeTokenInResponse", "true");
            builder.UseSetting("Mongo:ConnectionString", mongo);
            builder.UseSetting("Mongo:Database", _banco);
            if (logs is not null)
                builder.ConfigureTestServices(services => services.AddSingleton(logs));
        });

    private static async Task<(string Email, string Token, string Correlacao)> PreCadastrarAsync(HttpClient client)
    {
        var email = $"mongo-{Guid.NewGuid():N}@fcg.test";
        var resposta = await client.PostAsJsonAsync("/api/usuario/pre-register",
            new { name = Nome, email, password = SenhaDeTeste });
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        return (email, corpo.GetProperty("activationToken").GetString()!,
            resposta.Headers.GetValues("x-correlation-id").Single());
    }

    // A gravação no Mongo acontece depois da resposta.
    private async Task<BsonDocument> AguardarEventoAsync(string tipo, string? correlacao = null)
    {
        var filtro = Builders<BsonDocument>.Filter.Eq("eventType", tipo);
        if (correlacao is not null)
            filtro &= Builders<BsonDocument>.Filter.Eq("correlationId", correlacao);

        for (var tentativa = 0; tentativa < 100; tentativa++)
        {
            var documento = await Eventos.Find(filtro).FirstOrDefaultAsync();
            if (documento is not null) return documento;
            await Task.Delay(100);
        }

        throw new Xunit.Sdk.XunitException($"O evento {tipo} não chegou ao Mongo em 10 s.");
    }

    [Fact]
    public async Task Evento_chega_com_o_contrato_completo_e_sem_dados_pessoais()
    {
        using var api = Api(Servidor);
        using var client = api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var (email, token, correlacao) = await PreCadastrarAsync(client);

        var documento = await AguardarEventoAsync("UsuarioPreCadastrado", correlacao);

        Assert.Equal(
            ["_id", "aggregateId", "aggregateName", "correlationId", "eventType", "eventVersion", "occurredAt", "payload"],
            documento.Names.Order(StringComparer.Ordinal));
        Assert.True(Guid.TryParse(documento["_id"].AsString, out _));
        Assert.True(Guid.TryParse(documento["aggregateId"].AsString, out _));
        Assert.Equal("Usuario", documento["aggregateName"].AsString);
        Assert.Equal(1, documento["eventVersion"].AsInt32);
        Assert.Equal(BsonType.DateTime, documento["occurredAt"].BsonType);
        Assert.Equal(BsonType.Document, documento["payload"].BsonType);

        var texto = documento.ToJson();
        Assert.DoesNotContain(email, texto);
        Assert.DoesNotContain(Nome, texto);
        Assert.DoesNotContain(SenhaDeTeste, texto);
        Assert.DoesNotContain(token, texto);
    }

    [Fact]
    public async Task Historico_de_um_agregado_fica_junto_e_indexado()
    {
        using var api = Api(Servidor);
        using var client = api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var (_, token, correlacao) = await PreCadastrarAsync(client);
        var cadastro = await AguardarEventoAsync("UsuarioPreCadastrado", correlacao);

        var ativacao = await client.PostAsync($"/api/usuario/activate?activationToken={token}", null);
        Assert.Equal(HttpStatusCode.OK, ativacao.StatusCode);
        var ativado = await AguardarEventoAsync("UsuarioAtivado");

        Assert.Equal(cadastro["aggregateId"], ativado["aggregateId"]);
        var indices = await (await Eventos.Indexes.ListAsync()).ToListAsync();
        var chaves = indices.Select(i => i["key"].AsBsonDocument.ToJson()).ToList();
        Assert.Contains(new BsonDocument { { "aggregateId", 1 }, { "occurredAt", 1 } }.ToJson(), chaves);
        Assert.Contains(new BsonDocument("eventType", 1).ToJson(), chaves);
    }

    [Fact]
    public async Task Com_o_Mongo_fora_do_ar_o_pedido_funciona_sem_esperar_por_ele()
    {
        var logs = new CapturaDeLog();
        // Porta sem servidor. O prazo de conexão é bem maior que o aceito para o pedido.
        using var api = Api("mongodb://localhost:1/?serverSelectionTimeoutMS=5000&connectTimeoutMS=5000", logs);
        using var client = api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        (await client.GetAsync("/api/usuario/public-info")).EnsureSuccessStatusCode();

        var cronometro = Stopwatch.StartNew();
        await PreCadastrarAsync(client);
        cronometro.Stop();

        Assert.True(cronometro.Elapsed < TimeSpan.FromSeconds(3), $"o pedido levou {cronometro.Elapsed}");
        for (var tentativa = 0; tentativa < 150 && !logs.Eventos.Any(AvisoDoMongo); tentativa++)
            await Task.Delay(100);
        Assert.Contains(logs.Eventos, AvisoDoMongo);
        Assert.DoesNotContain(logs.Eventos, e => e.Level >= LogEventLevel.Error);
    }

    private static bool AvisoDoMongo(LogEvent evento) =>
        evento.Level == LogEventLevel.Warning && evento.RenderMessage().Contains("MongoDB");

    private sealed class CapturaDeLog : ILogEventSink
    {
        private readonly ConcurrentQueue<LogEvent> _eventos = new();

        public IEnumerable<LogEvent> Eventos => _eventos;

        public void Emit(LogEvent logEvent) => _eventos.Enqueue(logEvent);
    }
}
