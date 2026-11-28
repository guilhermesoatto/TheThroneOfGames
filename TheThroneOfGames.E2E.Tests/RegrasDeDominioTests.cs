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

    // ---- Contrato do catálogo ----------------------------------------------

    [Fact]
    public async Task Jogo_excluido_so_volta_por_acao_explicita() // R5 e R17
    {
        var admin = await AdminAsync();
        var name = $"Jogo {Guid.NewGuid():N}";
        var gameId = await admin.CreateGameAsync(name);
        await admin.DeleteAsync($"/api/admin/game/{gameId}");

        var enable = await admin.PostAsync($"/api/admin/game/{gameId}/enable", content: null);
        var catalog = await admin.GetFromJsonAsync<JsonElement>("/api/game?pageSize=100");

        Assert.Equal(HttpStatusCode.NoContent, enable.StatusCode);
        Assert.Contains(name, catalog.GetProperty("items").EnumerateArray().Select(g => g.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task Jogo_com_nome_repetido_retorna_409() // R8
    {
        var admin = await AdminAsync();
        var name = $"Jogo {Guid.NewGuid():N}";
        await admin.CreateGameAsync(name);

        var duplicate = await admin.PostAsJsonAsync("/api/admin/game",
            new { name = name.ToUpperInvariant(), genre = "RPG", price = 10m });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Jogo_sem_preco_e_recusado_e_preco_alto_e_aceito() // R8: sem teto
    {
        var admin = await AdminAsync();

        var semPreco = await admin.PostAsJsonAsync("/api/admin/game",
            new { name = $"Jogo {Guid.NewGuid():N}", genre = "RPG" });
        var caro = await admin.PostAsJsonAsync("/api/admin/game",
            new { name = $"Jogo {Guid.NewGuid():N}", genre = "RPG", price = 25000m, supplier = "Estúdio Aurora" });

        Assert.Equal(HttpStatusCode.BadRequest, semPreco.StatusCode);
        Assert.Equal(HttpStatusCode.Created, caro.StatusCode);
        Assert.Equal("Estúdio Aurora", (await caro.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("supplier").GetString());
    }

    [Fact]
    public async Task Erro_de_regra_responde_problem_json_com_codigo_e_correlation_id()
    {
        var admin = await AdminAsync();

        var response = await admin.PostAsJsonAsync("/api/admin/promotion", Promocao(140));
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("desconto.fora_da_faixa", problem.GetProperty("code").GetString());
        Assert.Equal(response.Headers.GetValues("x-correlation-id").Single(),
            problem.GetProperty("correlationId").GetString());
    }

    // ---- Promoções ---------------------------------------------------------

    [Fact]
    public async Task Promocao_combina_alvos_e_excluir_a_encerra_sem_apagar() // R6 e R16
    {
        var admin = await AdminAsync();
        var gameId = await admin.CreateGameAsync($"Jogo {Guid.NewGuid():N}");

        var create = await admin.PostAsJsonAsync("/api/admin/promotion", new
        {
            title = "Semana especial",
            discountPercent = 30,
            startsAt = DateTimeOffset.UtcNow.AddDays(-1),
            endsAt = DateTimeOffset.UtcNow.AddDays(5),
            categories = new[] { "Corrida" },
            suppliers = new[] { "Estúdio Aurora" },
            gameIds = new[] { gameId }
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var url = $"/api/admin/promotion/{created.GetProperty("id").GetGuid()}";
        Assert.True(created.GetProperty("isActive").GetBoolean());
        Assert.Equal(gameId, created.GetProperty("gameIds")[0].GetGuid());

        var delete = await admin.DeleteAsync(url);
        var afterDelete = await admin.GetFromJsonAsync<JsonElement>(url);
        var deleteAgain = await admin.DeleteAsync(url);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.False(afterDelete.GetProperty("isActive").GetBoolean());
        Assert.NotEqual(JsonValueKind.Null, afterDelete.GetProperty("endedAt").ValueKind);
        Assert.Equal(HttpStatusCode.Conflict, deleteAgain.StatusCode);
    }

    [Fact]
    public async Task Promocao_com_jogo_inexistente_e_recusada()
    {
        var admin = await AdminAsync();

        var response = await admin.PostAsJsonAsync("/api/admin/promotion", new
        {
            title = "Fantasma",
            discountPercent = 10,
            startsAt = DateTimeOffset.UtcNow,
            endsAt = DateTimeOffset.UtcNow.AddDays(1),
            gameIds = new[] { Guid.NewGuid() }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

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
