using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace TheThroneOfGames.E2E.Tests;

/// <summary>Regras de negócio observadas pelo contrato HTTP.</summary>
public sealed class RegrasDeDominioTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private async Task<HttpClient> AdminAsync()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await client.AuthenticateAsync(TestAccounts.AdminEmail, TestAccounts.AdminPassword);
        return client;
    }

    private static object Promocao(int desconto, string[]? categorias = null) => new
    {
        title = "Semana do RPG",
        discountPercent = desconto,
        startsAt = DateTimeOffset.UtcNow.AddDays(-1),
        endsAt = DateTimeOffset.UtcNow.AddDays(5),
        categories = categorias ?? ["RPG"]
    };

    // ---- F11: valores fora da faixa ---------------------------------------

    [Theory]
    [InlineData(-0.40)]
    [InlineData(-0.01)]
    public async Task F11_preco_negativo_e_recusado(double preco)
    {
        var admin = await AdminAsync();

        var response = await admin.PostAsJsonAsync("/api/admin/game",
            new { name = $"Jogo {Guid.NewGuid():N}", genre = "RPG", price = (decimal)preco });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(91)]
    [InlineData(140)]
    [InlineData(-40)]
    public async Task F11_desconto_fora_de_1_a_90_e_recusado(int desconto)
    {
        var admin = await AdminAsync();

        var response = await admin.PostAsJsonAsync("/api/admin/promotion", Promocao(desconto));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---- F12: atualização não reativa jogo excluído ------------------------

    [Fact]
    public async Task F12_atualizar_jogo_excluido_nao_o_devolve_ao_catalogo()
    {
        var admin = await AdminAsync();
        var gameId = await admin.CreateGameAsync($"Jogo {Guid.NewGuid():N}");
        await admin.DeleteAsync($"/api/admin/game/{gameId}");

        var update = await admin.PutAsJsonAsync($"/api/admin/game/{gameId}",
            new { name = $"Renomeado {Guid.NewGuid():N}", genre = "RPG", price = 10m });
        var game = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/game/{gameId}");

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.False(game.GetProperty("isAvailable").GetBoolean());
    }

    // ---- R14: o Admin não age sobre a própria conta ------------------------

    [Fact]
    public async Task R14_admin_nao_rebaixa_nem_desativa_a_propria_conta()
    {
        var admin = await AdminAsync();
        var ownId = await admin.FindUserIdAsync(TestAccounts.AdminEmail);

        var demote = await admin.PutAsJsonAsync($"/api/admin/user-management/{ownId}/role", new { role = "User" });
        var disable = await admin.PostAsync($"/api/admin/user-management/{ownId}/disable", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, demote.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, disable.StatusCode);
    }
}
