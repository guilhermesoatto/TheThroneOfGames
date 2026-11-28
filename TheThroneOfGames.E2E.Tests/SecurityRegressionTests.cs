using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;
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

    // ---- F4: exclusão de jogo ----------------------------------------------

    [Fact]
    public async Task F4_excluir_jogo_o_torna_indisponivel_em_vez_de_apagar()
    {
        var admin = NewClient();
        await admin.AuthenticateAsync(TestAccounts.AdminEmail, TestAccounts.AdminPassword);
        var name = $"Jogo {Guid.NewGuid():N}";
        var gameId = await admin.CreateGameAsync(name);

        var delete = await admin.DeleteAsync($"/api/admin/game/{gameId}");
        var afterDelete = await admin.GetAsync($"/api/admin/game/{gameId}");
        var catalog = await admin.GetFromJsonAsync<JsonElement>("/api/game?pageSize=100");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.OK, afterDelete.StatusCode);
        Assert.False((await afterDelete.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isAvailable").GetBoolean());
        Assert.DoesNotContain(name, catalog.GetProperty("items").EnumerateArray().Select(g => g.GetProperty("name").GetString()));
    }

    // ---- F5: detalhes internos em erro 500 ---------------------------------

    [Fact]
    public async Task F5_erro_inesperado_nao_expoe_detalhes_internos()
    {
        using var failingHost = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddScoped<IJogoRepository, RepositorioQueFalha>()));
        var client = failingHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await client.AuthenticateAsync(TestAccounts.AdminEmail, TestAccounts.AdminPassword);

        var response = await client.GetAsync("/api/game");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain(RepositorioQueFalha.DetalheInterno, body);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var correlationId = response.Headers.GetValues("x-correlation-id").Single();
        Assert.Contains(correlationId, body);
    }

    // ---- F7: troca do próprio e-mail ---------------------------------------

    [Fact]
    public async Task F7_usuario_troca_o_proprio_email_e_continua_editando_o_perfil()
    {
        var client = NewClient();
        var oldEmail = TestAccounts.NewEmail("antigo");
        var newEmail = TestAccounts.NewEmail("novo");
        await client.CreateActiveUserAsync(oldEmail);
        await client.AuthenticateAsync(oldEmail, TestAccounts.UserPassword);

        var change = await client.PutAsJsonAsync("/api/usuario/profile", new { name = "Novo Nome", email = newEmail });
        // mesmo JWT, que ainda carrega o e-mail antigo
        var secondEdit = await client.PutAsJsonAsync("/api/usuario/profile", new { name = "Outro Nome", email = newEmail });
        var loginWithNew = await client.LoginAsync(newEmail, TestAccounts.UserPassword);
        var loginWithOld = await client.LoginAsync(oldEmail, TestAccounts.UserPassword);

        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondEdit.StatusCode);
        Assert.Equal(HttpStatusCode.OK, loginWithNew.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, loginWithOld.StatusCode);
    }

    [Fact]
    public async Task F7_perfil_nao_pode_assumir_email_de_outra_conta()
    {
        var client = NewClient();
        var email = TestAccounts.NewEmail();
        var taken = TestAccounts.NewEmail("ocupado");
        await client.CreateActiveUserAsync(taken);
        await client.CreateActiveUserAsync(email);
        await client.AuthenticateAsync(email, TestAccounts.UserPassword);

        var change = await client.PutAsJsonAsync("/api/usuario/profile", new { name = "Nome", email = taken });

        Assert.Equal(HttpStatusCode.Conflict, change.StatusCode);
    }

    // ---- F6: token inválido ------------------------------------------------

    [Fact]
    public async Task F6_token_de_ativacao_desconhecido_retorna_400()
    {
        var response = await NewClient().ActivateAsync(Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

/// <summary>Repositório que falha, para conferir o que sai em um erro inesperado.</summary>
internal sealed class RepositorioQueFalha : IJogoRepository
{
    public const string DetalheInterno = "falha-interna-no-servidor-de-banco-xyz";

    public Task<Pagina<Jogo>> BuscarDisponiveisAsync(FiltroDoCatalogo filtro, Paginacao paginacao,
        CancellationToken ct = default) => throw new InvalidOperationException(DetalheInterno);

    public Task<Jogo?> ObterPorIdAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<IReadOnlyList<Jogo>> ObterPorIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<bool> ExisteOutroComNomeAsync(string nome, Guid ignorarId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<IReadOnlyList<Jogo>> ListarAsync(CancellationToken ct = default) => throw new NotSupportedException();
    public Task AdicionarAsync(Jogo jogo, CancellationToken ct = default) => throw new NotSupportedException();
    public Task AtualizarAsync(Jogo jogo, CancellationToken ct = default) => throw new NotSupportedException();
}
