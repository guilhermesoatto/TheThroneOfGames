using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace TheThroneOfGames.E2E.Tests;

/// <summary>Credenciais de teste. Existem apenas dentro do host de teste.</summary>
internal static class TestAccounts
{
    public const string AdminName = "Admin de Teste";
    public const string AdminEmail = "admin@fcg.test";
    public const string AdminPassword = "Adm1n!Teste#Local";
    public const string UserPassword = "Str0ng!Pass";

    public static string NewEmail(string prefix = "jogador") => $"{prefix}-{Guid.NewGuid():N}@fcg.test";
}

/// <summary>Passos repetidos das jornadas HTTP.</summary>
internal static class ApiTestClient
{
    public static Task<HttpResponseMessage> PreRegisterAsync(this HttpClient client, string email, string password = TestAccounts.UserPassword) =>
        client.PostAsJsonAsync("/api/usuario/pre-register", new { name = "Jogador de Teste", email, password });

    public static async Task<string> ReadActivationTokenAsync(this HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("activationToken").GetString()!;
    }

    public static Task<HttpResponseMessage> ActivateAsync(this HttpClient client, string activationToken) =>
        client.PostAsync($"/api/usuario/activate?activationToken={Uri.EscapeDataString(activationToken)}", content: null);

    public static Task<HttpResponseMessage> LoginAsync(this HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/usuario/login", new { email, password });

    /// <summary>Faz login e passa a enviar o JWT nas próximas requisições deste cliente.</summary>
    public static async Task AuthenticateAsync(this HttpClient client, string email, string password)
    {
        var login = await client.LoginAsync(email, password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var jwt = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
    }

    /// <summary>Requer um cliente autenticado como Admin.</summary>
    public static async Task<Guid> CreateGameAsync(this HttpClient adminClient, string name)
    {
        var response = await adminClient.PostAsJsonAsync("/api/admin/game",
            new { name, genre = "RPG", price = 99.90m, isAvailable = true });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    /// <summary>Requer um cliente autenticado como Admin.</summary>
    public static async Task<Guid> FindUserIdAsync(this HttpClient adminClient, string email)
    {
        var users = await adminClient.GetFromJsonAsync<JsonElement>("/api/admin/user-management");
        return users.EnumerateArray()
            .Single(u => string.Equals(u.GetProperty("email").GetString(), email, StringComparison.OrdinalIgnoreCase))
            .GetProperty("id").GetGuid();
    }

    /// <summary>Cadastra e ativa um usuário comum; devolve o token de ativação já consumido.</summary>
    public static async Task<string> CreateActiveUserAsync(this HttpClient client, string email)
    {
        var activationToken = await (await client.PreRegisterAsync(email)).ReadActivationTokenAsync();
        Assert.Equal(HttpStatusCode.OK, (await client.ActivateAsync(activationToken)).StatusCode);
        return activationToken;
    }
}
