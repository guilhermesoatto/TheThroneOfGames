using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace TheThroneOfGames.Integration.Tests;

/// <summary>
/// Jornada HTTP completa contra a API real + SQL Server real (sem troca de provider):
/// Program.cs roda `Database.Migrate()` no banco de teste e todo o fluxo passa por SQL.
/// </summary>
[Collection(SqlServerCollection.Name)]
public sealed class ApiJourneySqlServerTests : IDisposable
{
    // Credenciais de teste: existem só no banco descartável desta suíte.
    private const string AdminEmail = "admin-it@fcg.test";
    private const string AdminPassword = "Adm1n!Teste#Local";

    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ApiJourneySqlServerTests(SqlServerFixture fixture)
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Test");
            builder.UseSetting("ConnectionStrings:DefaultConnection", fixture.ConnectionString);
            builder.UseSetting("Jwt:Key", "integration-super-secret-signing-key-32-chars-min");
            builder.UseSetting("Jwt:Issuer", "TheThroneOfGamesAPI");
            builder.UseSetting("Jwt:Audience", "TheThroneOfGamesAPIUsers");
            builder.UseSetting("Seed:Admin:Name", "Admin IT");
            builder.UseSetting("Seed:Admin:Email", AdminEmail);
            builder.UseSetting("Seed:Admin:Password", AdminPassword);
        });
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    [Fact]
    public async Task Seeded_admin_logs_in_and_creates_game_over_real_sql_server()
    {
        var login = await _client.PostAsJsonAsync("/api/usuario/login", new { email = AdminEmail, password = AdminPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var jwt = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);

        var createGame = await _client.PostAsJsonAsync("/api/admin/game",
            new { name = $"Game {Guid.NewGuid():N}", genre = "RPG", price = 149.90m, isAvailable = true });
        Assert.Equal(HttpStatusCode.Created, createGame.StatusCode);

        var list = await _client.GetFromJsonAsync<JsonElement>("/api/admin/game");
        Assert.True(list.GetArrayLength() >= 1);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
