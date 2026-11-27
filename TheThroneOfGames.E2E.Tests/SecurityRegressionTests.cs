using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace TheThroneOfGames.E2E.Tests;

/// <summary>
/// Um teste por falha do diagnóstico (docs/fase-1/PLANO-FASE-1.md, seção 4).
/// Cada um foi escrito antes da correção correspondente.
/// </summary>
public sealed class SecurityRegressionTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public SecurityRegressionTests(CustomWebApplicationFactory factory) => _factory = factory;

    private HttpClient NewClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    // ---- F1: perfil de acesso ---------------------------------------------

    [Fact]
    public async Task F1_cadastro_publico_ignora_perfil_enviado_pelo_cliente()
    {
        var client = NewClient();
        var email = TestAccounts.NewEmail("intruso");
        var preRegister = await client.PostAsJsonAsync("/api/usuario/pre-register",
            new { name = "Intruso", email, password = TestAccounts.UserPassword, role = "Admin" });
        var activationToken = await preRegister.ReadActivationTokenAsync();
        await client.ActivateAsync(activationToken);

        var login = await client.LoginAsync(email, TestAccounts.UserPassword);
        var role = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("role").GetString();
        await client.AuthenticateAsync(email, TestAccounts.UserPassword);
        var adminArea = await client.GetAsync("/api/admin/game");

        Assert.Equal("User", role);
        Assert.Equal(HttpStatusCode.Forbidden, adminArea.StatusCode);
    }

    [Fact]
    public async Task F1_primeiro_admin_vem_da_configuracao()
    {
        var client = NewClient();

        await client.AuthenticateAsync(TestAccounts.AdminEmail, TestAccounts.AdminPassword);
        var adminArea = await client.GetAsync("/api/admin/game");

        Assert.Equal(HttpStatusCode.OK, adminArea.StatusCode);
    }

    [Fact]
    public async Task F1_rota_de_cadastro_duplicada_foi_removida()
    {
        var response = await NewClient().PostAsJsonAsync("/api/usuario/register",
            new { name = "X", email = TestAccounts.NewEmail(), password = TestAccounts.UserPassword, role = "Admin" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
