using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TheThroneOfGames.Domain.Catalogo;
using Xunit;

namespace TheThroneOfGames.E2E.Tests;

/// <summary>
/// GraphQL somente de leitura sobre o catálogo: quem consulta escolhe os campos e combina os
/// filtros. As regras são as mesmas da rota REST.
/// </summary>
public sealed class GraphQlTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private async Task<(HttpClient Admin, HttpClient User)> ClientsAsync()
    {
        var admin = factory.CreateClient();
        await admin.AuthenticateAsync(TestAccounts.AdminEmail, TestAccounts.AdminPassword);
        var user = factory.CreateClient();
        var email = TestAccounts.NewEmail("graphql");
        await user.CreateActiveUserAsync(email);
        await user.AuthenticateAsync(email, TestAccounts.UserPassword);
        return (admin, user);
    }

    private static async Task<Guid> CreateAsync(HttpClient admin, string name, string genre, string? supplier,
        decimal price)
    {
        var response = await admin.PostAsJsonAsync("/api/admin/game", new { name, genre, supplier, price });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<JsonElement> QueryAsync(HttpClient client, string query, object? variables = null)
    {
        var response = await client.PostAsJsonAsync("/graphql", new { query, variables });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static JsonElement Games(JsonElement result)
    {
        Assert.False(result.TryGetProperty("errors", out var errors), errors.ToString());
        return result.GetProperty("data").GetProperty("games");
    }

    [Fact]
    public async Task Sem_token_a_consulta_e_recusada()
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/graphql", new { query = "{ games { totalItems } }" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Devolve_so_os_campos_pedidos_com_o_preco_vigente()
    {
        var (admin, user) = await ClientsAsync();
        var tag = Guid.NewGuid().ToString("N")[..12];
        var gameId = await CreateAsync(admin, $"Reinos {tag}", "RPG", "Norte", 200m);
        var now = DateTimeOffset.UtcNow;
        var promotion = await admin.PostAsJsonAsync("/api/admin/promotion", new
        {
            title = $"GraphQL {tag}", discountPercent = 25, startsAt = now.AddDays(-1), endsAt = now.AddDays(1),
            gameIds = new[] { gameId }
        });
        Assert.Equal(HttpStatusCode.Created, promotion.StatusCode);

        var games = Games(await QueryAsync(user,
            "query($search: String) { games(search: $search) { totalItems items { name currentPrice } } }",
            new { search = tag }));

        Assert.Equal(1, games.GetProperty("totalItems").GetInt32());
        var item = Assert.Single(games.GetProperty("items").EnumerateArray());
        Assert.Equal(["currentPrice", "name"], item.EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(150m, item.GetProperty("currentPrice").GetDecimal());
    }

    [Fact]
    public async Task Combina_filtros_e_paginacao_e_ignora_jogos_fora_do_catalogo()
    {
        var (admin, user) = await ClientsAsync();
        var tag = Guid.NewGuid().ToString("N")[..12];
        await CreateAsync(admin, $"A {tag}", "RPG", $"Forja {tag}", 10m);
        await CreateAsync(admin, $"B {tag}", "RPG", $"Forja {tag}", 20m);
        await CreateAsync(admin, $"C {tag}", "Corrida", $"Forja {tag}", 30m);
        await CreateAsync(admin, $"D {tag}", "RPG", "Outro", 40m);
        var removed = await CreateAsync(admin, $"E {tag}", "RPG", $"Forja {tag}", 50m);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/game/{removed}")).StatusCode);

        var games = Games(await QueryAsync(user, """
            query($supplier: String) {
              games(genre: "rpg", supplier: $supplier, page: 2, pageSize: 1) {
                page pageSize totalItems totalPages
                items { id name genre supplier description price currentPrice discountPercent promotionId }
              }
            }
            """, new { supplier = $"Forja {tag}" }));

        Assert.Equal(2, games.GetProperty("totalItems").GetInt32());
        Assert.Equal(2, games.GetProperty("totalPages").GetInt32());
        Assert.Equal(2, games.GetProperty("page").GetInt32());
        var item = Assert.Single(games.GetProperty("items").EnumerateArray());
        Assert.Equal($"B {tag}", item.GetProperty("name").GetString());
        Assert.Equal(20m, item.GetProperty("price").GetDecimal());
        Assert.Equal(JsonValueKind.Null, item.GetProperty("discountPercent").ValueKind);
    }

    [Fact]
    public async Task Pagina_grande_demais_volta_como_erro_com_o_codigo_do_dominio()
    {
        var (_, user) = await ClientsAsync();

        var result = await QueryAsync(user, "{ games(pageSize: 101) { totalItems } }");

        var error = Assert.Single(result.GetProperty("errors").EnumerateArray());
        Assert.Equal("paginacao.tamanho_invalido", error.GetProperty("extensions").GetProperty("code").GetString());
        Assert.Contains("100", error.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Nao_ha_mutacoes()
    {
        var (admin, _) = await ClientsAsync();

        var response = await admin.PostAsJsonAsync("/graphql", new { query = "mutation { __typename }" });
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(result.TryGetProperty("errors", out _), result.ToString());
        Assert.False(result.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object,
            result.ToString());
    }

    [Fact]
    public async Task Consulta_que_repete_o_catalogo_muitas_vezes_e_recusada_sem_executar()
    {
        var (_, user) = await ClientsAsync();
        var repeated = string.Join(" ", Enumerable.Range(0, 100)
            .Select(i => $"a{i}: games(pageSize: 100) {{ totalItems items {{ name currentPrice }} }}"));

        var response = await user.PostAsJsonAsync("/graphql", new { query = $"{{ {repeated} }}" });
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(result.TryGetProperty("errors", out _), "a consulta foi aceita");
        Assert.False(result.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object,
            "a consulta foi executada");
    }

    [Fact]
    public async Task Falha_inesperada_nao_mostra_o_detalhe_e_leva_o_correlation_id()
    {
        using var failing = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddScoped<IJogoRepository, RepositorioQueFalha>()));
        var client = failing.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await client.AuthenticateAsync(TestAccounts.AdminEmail, TestAccounts.AdminPassword);

        var response = await client.PostAsJsonAsync("/graphql", new { query = "{ games { totalItems } }" });
        var body = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain(RepositorioQueFalha.DetalheInterno, body);
        var error = Assert.Single(JsonDocument.Parse(body).RootElement.GetProperty("errors").EnumerateArray());
        Assert.Equal(response.Headers.GetValues("x-correlation-id").Single(),
            error.GetProperty("extensions").GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task Fora_do_desenvolvimento_a_tela_e_a_leitura_do_esquema_ficam_desligadas()
    {
        var (admin, _) = await ClientsAsync();
        admin.DefaultRequestHeaders.Accept.ParseAdd("text/html,*/*;q=0.8");

        var page = await admin.GetAsync("/graphql-ui/");
        var schema = await admin.PostAsJsonAsync("/graphql", new { query = "{ __schema { queryType { name } } }" });

        Assert.Equal(HttpStatusCode.NotFound, page.StatusCode);
        Assert.Contains("Introspection is not allowed", await schema.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_tela_ligada_e_servida_pela_API_sem_CDN_e_consegue_ler_o_esquema()
    {
        using var demo = factory.WithWebHostBuilder(builder => builder.UseSetting("GraphQL:Ide", "true"));
        var client = demo.CreateClient();
        // A página é entregue a quem pede HTML, como um navegador.
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/json;q=0.9,*/*;q=0.8");

        var page = await client.GetAsync("/graphql-ui/");
        var html = await page.Content.ReadAsStringAsync();
        await client.AuthenticateAsync(TestAccounts.AdminEmail, TestAccounts.AdminPassword);
        var schema = await QueryAsync(client, "{ __schema { queryType { name } mutationType { name } } }");

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.DoesNotContain("cdn.chillicream.com", html);
        Assert.False(schema.TryGetProperty("errors", out var errors), errors.ToString());
        var root = schema.GetProperty("data").GetProperty("__schema");
        Assert.Equal("Query", root.GetProperty("queryType").GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("mutationType").ValueKind);
    }
}
