using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace TheThroneOfGames.E2E.Tests;

/// <summary>Administração de usuários: cadastrar, editar e excluir (R11, R13 e R14).</summary>
public sealed class AdministracaoDeUsuariosTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private const string Base = "/api/admin/user-management";

    private HttpClient NewClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private async Task<HttpClient> AdminAsync()
    {
        var client = NewClient();
        await client.AuthenticateAsync(TestAccounts.AdminEmail, TestAccounts.AdminPassword);
        return client;
    }

    private static Task<HttpResponseMessage> CreateAsync(HttpClient admin, string email, string role = "User",
        string password = TestAccounts.UserPassword) =>
        admin.PostAsJsonAsync(Base, new { name = "Criado pelo Admin", email, password, role });

    private static async Task<Guid> ReadIdAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

    [Theory]
    [InlineData("User")]
    [InlineData("Admin")]
    public async Task Conta_criada_pelo_admin_ja_nasce_ativa_com_o_perfil_escolhido(string role)
    {
        var admin = await AdminAsync();
        var email = TestAccounts.NewEmail("criado");

        var create = await CreateAsync(admin, email, role);
        var login = await NewClient().LoginAsync(email, TestAccounts.UserPassword);

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Active", created.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(role, (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("role").GetString());
    }

    [Fact]
    public async Task Cadastro_pelo_admin_valida_senha_perfil_e_email()
    {
        var admin = await AdminAsync();
        var email = TestAccounts.NewEmail("criado");
        Assert.Equal(HttpStatusCode.Created, (await CreateAsync(admin, email)).StatusCode);

        var weak = await CreateAsync(admin, TestAccounts.NewEmail(), password: "12345678");
        var badRole = await CreateAsync(admin, TestAccounts.NewEmail(), role: "Root");
        var duplicate = await CreateAsync(admin, email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badRole.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Admin_edita_nome_e_email_sem_repetir_o_de_outra_conta()
    {
        var admin = await AdminAsync();
        var taken = TestAccounts.NewEmail("ocupado");
        await CreateAsync(admin, taken);
        var id = await ReadIdAsync(await CreateAsync(admin, TestAccounts.NewEmail()));
        var newEmail = TestAccounts.NewEmail("editado");

        var update = await admin.PutAsJsonAsync($"{Base}/{id}", new { name = "Nome Editado", email = newEmail });
        var conflict = await admin.PutAsJsonAsync($"{Base}/{id}", new { name = "Nome Editado", email = taken });
        var user = await admin.GetFromJsonAsync<JsonElement>($"{Base}/{id}");

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal("Nome Editado", user.GetProperty("name").GetString());
        Assert.Equal(newEmail, user.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Excluir_usuario_desativa_a_conta_sem_apagar()
    {
        var admin = await AdminAsync();
        var email = TestAccounts.NewEmail("excluido");
        var id = await ReadIdAsync(await CreateAsync(admin, email));

        var delete = await admin.DeleteAsync($"{Base}/{id}");
        var user = await admin.GetFromJsonAsync<JsonElement>($"{Base}/{id}");
        var login = await NewClient().LoginAsync(email, TestAccounts.UserPassword);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal("Disabled", user.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Admin_nao_exclui_a_propria_conta_e_usuario_comum_nao_administra()
    {
        var admin = await AdminAsync();
        var ownId = await admin.FindUserIdAsync(TestAccounts.AdminEmail);
        var common = NewClient();
        var email = TestAccounts.NewEmail();
        await common.CreateActiveUserAsync(email);
        await common.AuthenticateAsync(email, TestAccounts.UserPassword);

        var self = await admin.DeleteAsync($"{Base}/{ownId}");
        var forbidden = await CreateAsync(common, TestAccounts.NewEmail(), "Admin");

        Assert.Equal(HttpStatusCode.Forbidden, self.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }
}
