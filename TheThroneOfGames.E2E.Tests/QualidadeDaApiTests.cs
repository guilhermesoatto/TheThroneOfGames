using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace TheThroneOfGames.E2E.Tests;

/// <summary>Contrato de erros, métricas de negócio e exposição do token de ativação (R10).</summary>
public sealed class QualidadeDaApiTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly WebApplicationFactoryClientOptions Options = new() { AllowAutoRedirect = false };

    private HttpClient NewClient() => factory.CreateClient(Options);

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(response.Headers.GetValues("x-correlation-id").Single(),
            problem.GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task Sem_token_responde_401_em_problem_json()
    {
        await AssertProblemAsync(await NewClient().GetAsync("/api/library"), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Sem_permissao_responde_403_em_problem_json()
    {
        var client = NewClient();
        var email = TestAccounts.NewEmail();
        await client.CreateActiveUserAsync(email);
        await client.AuthenticateAsync(email, TestAccounts.UserPassword);

        await AssertProblemAsync(await client.GetAsync("/api/admin/game"), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Corpo_invalido_e_rota_inexistente_tambem_respondem_problem_json()
    {
        var admin = NewClient();
        await admin.AuthenticateAsync(TestAccounts.AdminEmail, TestAccounts.AdminPassword);

        var invalidBody = await admin.PostAsJsonAsync("/api/admin/game", new { name = "Sem preço", genre = "RPG" });
        var unknownRoute = await admin.GetAsync("/api/nao-existe");

        await AssertProblemAsync(invalidBody, HttpStatusCode.BadRequest);
        await AssertProblemAsync(unknownRoute, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task R10_sem_a_configuracao_o_token_de_ativacao_nao_volta_na_resposta()
    {
        using var production = factory.WithWebHostBuilder(
            builder => builder.UseSetting("Activation:ExposeTokenInResponse", "false"));

        var response = await production.CreateClient(Options).PreRegisterAsync(TestAccounts.NewEmail());
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(body.TryGetProperty("activationToken", out _));
        Assert.True(body.TryGetProperty("message", out _));
    }

    [Fact]
    public async Task Metricas_de_negocio_contam_eventos_e_logins_recusados()
    {
        var client = NewClient();
        await client.PreRegisterAsync(TestAccounts.NewEmail());
        await client.LoginAsync(TestAccounts.NewEmail(), "Senha!errada1");

        var metrics = await client.GetStringAsync("/metrics");

        Assert.Contains("fcg_domain_events_total{event_type=\"UsuarioPreCadastrado\"}", metrics);
        Assert.Contains("fcg_login_failures_total", metrics);
    }
}
