using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Infrastructure.Persistence;
using Xunit;

namespace TheThroneOfGames.Integration.Tests;

/// <summary>
/// Dois pedidos gravam o mesmo e-mail ao mesmo tempo e o índice único recusa o segundo. A mensagem
/// do SQL Server repete o valor duplicado, então este caminho não pode levar a exceção ao log.
/// </summary>
[Collection(SqlServerCollection.Name)]
public sealed class LogDeConflitoSqlServerTests(SqlServerFixture fixture)
{
    // Credenciais de teste: existem só no banco descartável desta suíte.
    private const string SenhaDeTeste = "C0rrida!Teste#Local";

    [Fact]
    public async Task Cadastro_simultaneo_do_mesmo_email_responde_409_sem_levar_o_email_ao_log()
    {
        var email = $"corrida-{Guid.NewGuid():N}@fcg.test";
        var logs = new CapturaDeLog();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Test");
            builder.UseSetting("ConnectionStrings:DefaultConnection", fixture.ConnectionString);
            builder.UseSetting("Jwt:Key", "integration-super-secret-signing-key-32-chars-min");
            builder.UseSetting("Jwt:Issuer", "TheThroneOfGamesAPI");
            builder.UseSetting("Jwt:Audience", "TheThroneOfGamesAPIUsers");
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<ILogEventSink>(logs);
                services.AddDbContext<MainDbContext>(options =>
                    options.AddInterceptors(new OutroPedidoGravaAntes(fixture, email)));
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var resposta = await client.PostAsJsonAsync("/api/usuario/pre-register",
            new { name = "Corrida", email, password = SenhaDeTeste });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        var resumo = Assert.Single(logs.Eventos,
            e => e.Properties.ContainsKey("StatusCode") && e.Properties.ContainsKey("Elapsed"));
        Assert.Equal("409", resumo.Properties["StatusCode"].ToString());
        var comEmail = logs.Eventos.Where(e => Texto(e).Contains(email, StringComparison.OrdinalIgnoreCase))
            .Select(Origem).ToList();
        Assert.True(comEmail.Count == 0, "E-mail no log: " + string.Join("; ", comEmail));
        var erros = logs.Eventos.Where(e => e.Level >= LogEventLevel.Error).Select(Origem).ToList();
        Assert.True(erros.Count == 0, "Conflito registrado como erro: " + string.Join("; ", erros));

        var problema = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(problema.GetProperty("correlationId").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(problema.GetProperty("traceId").GetString()));
        Assert.DoesNotContain(email, problema.ToString());
    }

    private static string Texto(LogEvent evento) =>
        $"{evento.RenderMessage()} {evento.Exception} {string.Join(' ', evento.Properties.Values)}";

    private static string Origem(LogEvent evento) =>
        $"{evento.Level} {evento.Properties.GetValueOrDefault("SourceContext")}";

    private sealed class CapturaDeLog : ILogEventSink
    {
        private readonly ConcurrentQueue<LogEvent> _eventos = new();

        public IEnumerable<LogEvent> Eventos => _eventos;

        public void Emit(LogEvent logEvent) => _eventos.Enqueue(logEvent);
    }

    /// <summary>Grava o mesmo e-mail entre a checagem da API e a gravação dela, sem depender de sorte.</summary>
    private sealed class OutroPedidoGravaAntes(SqlServerFixture fixture, string email) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var gravandoOEmail = eventData.Context!.ChangeTracker.Entries<Usuario>()
                .Any(e => e.State == EntityState.Added && e.Entity.Email.Valor == email);
            if (gravandoOEmail)
            {
                await using var outro = fixture.NewContext();
                outro.Add(Usuario.PreCadastrar("Primeiro", Email.Criar(email).Value, "hash-de-teste",
                    Guid.NewGuid().ToString(), DateTimeOffset.UtcNow).Value);
                await outro.SaveChangesAsync(cancellationToken);
            }

            return result;
        }
    }
}
