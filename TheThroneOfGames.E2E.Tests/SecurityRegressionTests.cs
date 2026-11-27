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

    // ---- F2: token de ativação --------------------------------------------

    [Fact]
    public async Task F2_token_de_ativacao_nao_pode_ser_reutilizado()
    {
        var client = NewClient();
        var activationToken = await client.CreateActiveUserAsync(TestAccounts.NewEmail());

        var secondUse = await client.ActivateAsync(activationToken);

        Assert.Equal(HttpStatusCode.BadRequest, secondUse.StatusCode);
    }

    [Fact]
    public async Task F2_conta_desativada_nao_se_reativa_com_o_token_antigo()
    {
        var client = NewClient();
        var email = TestAccounts.NewEmail();
        var activationToken = await client.CreateActiveUserAsync(email);
        await DisableAsAdminAsync(email);

        await client.ActivateAsync(activationToken);
        var login = await client.LoginAsync(email, TestAccounts.UserPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task F2_conta_pendente_desativada_pelo_admin_nao_pode_ser_ativada()
    {
        var client = NewClient();
        var email = TestAccounts.NewEmail();
        var activationToken = await (await client.PreRegisterAsync(email)).ReadActivationTokenAsync();
        await DisableAsAdminAsync(email);

        var activation = await client.ActivateAsync(activationToken);
        var login = await client.LoginAsync(email, TestAccounts.UserPassword);

        Assert.Equal(HttpStatusCode.BadRequest, activation.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    private async Task DisableAsAdminAsync(string email)
    {
        var admin = NewClient();
        await admin.AuthenticateAsync(TestAccounts.AdminEmail, TestAccounts.AdminPassword);
        var userId = await admin.FindUserIdAsync(email);
        var disable = await admin.PostAsync($"/api/admin/user-management/{userId}/disable", content: null);
        Assert.Equal(HttpStatusCode.OK, disable.StatusCode);
    }

    // ---- F3: e-mail único --------------------------------------------------

    [Fact]
    public async Task F3_email_repetido_retorna_409_mesmo_com_outra_caixa()
    {
        var client = NewClient();
        var email = TestAccounts.NewEmail();
        Assert.Equal(HttpStatusCode.OK, (await client.PreRegisterAsync(email)).StatusCode);

        var duplicate = await client.PreRegisterAsync(email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task F3_login_ignora_maiusculas_no_email()
    {
        var client = NewClient();
        var email = TestAccounts.NewEmail();
        await client.CreateActiveUserAsync(email);

        var login = await client.LoginAsync(email.ToUpperInvariant(), TestAccounts.UserPassword);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    // ---- F6: token inválido ------------------------------------------------

    [Fact]
    public async Task F6_token_de_ativacao_desconhecido_retorna_400()
    {
        var response = await NewClient().ActivateAsync(Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
