using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace TheThroneOfGames.E2E.Tests;

/// <summary>Catálogo do usuário: preço vigente, filtros e paginação.</summary>
public sealed class CatalogoTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private async Task<HttpClient> AdminAsync()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await client.AuthenticateAsync(TestAccounts.AdminEmail, TestAccounts.AdminPassword);
        return client;
    }

    private static async Task CreateAsync(HttpClient admin, string name, string genre, decimal price,
        string? supplier = null)
    {
        var response = await admin.PostAsJsonAsync("/api/admin/game", new { name, genre, price, supplier });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static string[] Names(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(g => g.GetProperty("name").GetString()!).ToArray();

    [Fact]
    public async Task Catalogo_pagina_o_resultado()
    {
        var admin = await AdminAsync();
        var genre = $"Genero {Guid.NewGuid():N}"[..40];
        foreach (var name in new[] { "C", "A", "B" })
            await CreateAsync(admin, $"{name} {genre}", genre, 10m);
        var url = $"/api/game?genre={Uri.EscapeDataString(genre)}&pageSize=2";

        var first = await admin.GetFromJsonAsync<JsonElement>(url);
        var second = await admin.GetFromJsonAsync<JsonElement>(url + "&page=2");

        Assert.Equal(3, first.GetProperty("totalItems").GetInt32());
        Assert.Equal(2, first.GetProperty("totalPages").GetInt32());
        Assert.Equal(1, first.GetProperty("page").GetInt32());
        Assert.Equal([$"A {genre}", $"B {genre}"], Names(first));
        Assert.Equal([$"C {genre}"], Names(second));
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task Catalogo_recusa_paginacao_fora_dos_limites(string query)
    {
        var admin = await AdminAsync();

        var response = await admin.GetAsync($"/api/game?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Catalogo_filtra_por_nome_genero_e_fornecedor_sem_diferenciar_maiusculas()
    {
        var admin = await AdminAsync();
        var mark = Guid.NewGuid().ToString("N")[..12];
        await CreateAsync(admin, $"Torre {mark}", $"Puzzle {mark}", 10m, $"Aurora {mark}");
        await CreateAsync(admin, $"Corrida {mark}", $"Esporte {mark}", 10m, $"Boreal {mark}");

        var byName = await admin.GetFromJsonAsync<JsonElement>($"/api/game?search=TORRE%20{mark}");
        var byGenre = await admin.GetFromJsonAsync<JsonElement>($"/api/game?genre=ESPORTE%20{mark}");
        var bySupplier = await admin.GetFromJsonAsync<JsonElement>($"/api/game?supplier=aurora%20{mark}");

        Assert.Equal([$"Torre {mark}"], Names(byName));
        Assert.Equal([$"Corrida {mark}"], Names(byGenre));
        Assert.Equal([$"Torre {mark}"], Names(bySupplier));
    }

    [Fact]
    public async Task Catalogo_mostra_o_preco_vigente_com_a_promocao()
    {
        var admin = await AdminAsync();
        var genre = $"Promo {Guid.NewGuid():N}"[..30];
        await CreateAsync(admin, $"Com desconto {genre}", genre, 100m);
        await CreateAsync(admin, $"Sem desconto {genre}", $"Outro {genre}"[..30], 100m);
        var promotion = await admin.PostAsJsonAsync("/api/admin/promotion", new
        {
            title = "Preço vigente",
            discountPercent = 25,
            startsAt = DateTimeOffset.UtcNow.AddDays(-1),
            endsAt = DateTimeOffset.UtcNow.AddDays(1),
            categories = new[] { genre }
        });
        Assert.Equal(HttpStatusCode.Created, promotion.StatusCode);

        var page = await admin.GetFromJsonAsync<JsonElement>($"/api/game?search={Uri.EscapeDataString(genre)}");
        var games = page.GetProperty("items").EnumerateArray()
            .ToDictionary(g => g.GetProperty("name").GetString()!);

        var discounted = games[$"Com desconto {genre}"];
        Assert.Equal(100m, discounted.GetProperty("price").GetDecimal());
        Assert.Equal(75m, discounted.GetProperty("currentPrice").GetDecimal());
        Assert.Equal(25, discounted.GetProperty("discountPercent").GetInt32());
        var full = games[$"Sem desconto {genre}"];
        Assert.Equal(100m, full.GetProperty("currentPrice").GetDecimal());
        Assert.Equal(JsonValueKind.Null, full.GetProperty("discountPercent").ValueKind);
    }
}
