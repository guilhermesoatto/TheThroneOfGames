using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace TheThroneOfGames.E2E.Tests;

/// <summary>O contrato publicado no Swagger.</summary>
public sealed class SwaggerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly string[] AnonymousRoutes =
    [
        "post /api/usuario/pre-register", "post /api/usuario/activate", "get /api/usuario/activate",
        "post /api/usuario/login", "get /api/usuario/public-info"
    ];

    private async Task<JsonElement> DocumentAsync()
    {
        var client = factory.WithWebHostBuilder(builder => builder.UseSetting("Swagger:Enabled", "true"))
            .CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        return await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
    }

    private static IEnumerable<(string Route, JsonElement Operation)> Operations(JsonElement document) =>
        from path in document.GetProperty("paths").EnumerateObject()
        from method in path.Value.EnumerateObject()
        select ($"{method.Name} {path.Name}", method.Value);

    [Fact]
    public async Task Documento_identifica_a_api_sem_textos_de_modelo()
    {
        var info = (await DocumentAsync()).GetProperty("info");

        Assert.Equal("FIAP Cloud Games API", info.GetProperty("title").GetString());
        var text = info.ToString();
        Assert.DoesNotContain("Minimal", text);
        Assert.DoesNotContain("seu.email", text);
        Assert.DoesNotContain("example.com", text);
    }

    [Fact]
    public async Task Toda_rota_tem_resumo_e_caminho_em_minusculas()
    {
        var operations = Operations(await DocumentAsync()).ToList();

        Assert.NotEmpty(operations);
        var withoutSummary = operations
            .Where(o => !o.Operation.TryGetProperty("summary", out var s) || string.IsNullOrWhiteSpace(s.GetString()))
            .Select(o => o.Route).ToList();
        Assert.True(withoutSummary.Count == 0, "Sem resumo: " + string.Join(", ", withoutSummary));
        var upperCase = operations
            .Select(o => o.Route.Split(' ')[1].Split('{')[0])
            .Where(path => path != path.ToLowerInvariant()).Distinct().ToList();
        Assert.True(upperCase.Count == 0, "Com maiúsculas: " + string.Join(", ", upperCase));
    }

    [Fact]
    public async Task So_as_rotas_protegidas_pedem_o_token_e_documentam_401()
    {
        var wrong = new List<string>();
        foreach (var (route, operation) in Operations(await DocumentAsync()))
        {
            var requiresToken = operation.TryGetProperty("security", out var security) && security.GetArrayLength() > 0;
            var documents401 = operation.GetProperty("responses").TryGetProperty("401", out _);
            var anonymous = AnonymousRoutes.Contains(route);
            if (requiresToken == anonymous || (!anonymous && !documents401))
                wrong.Add(route);
        }

        Assert.True(wrong.Count == 0, "Segurança incorreta: " + string.Join(", ", wrong));
    }

    [Fact]
    public async Task Secoes_seguem_a_ordem_da_jornada_e_separam_o_catalogo_da_administracao()
    {
        var document = await DocumentAsync();

        var sections = document.GetProperty("tags").EnumerateArray()
            .Select(tag => tag.GetProperty("name").GetString()).ToList();
        Assert.Equal(
            ["Conta", "Catálogo", "Biblioteca", "Admin: jogos", "Admin: promoções", "Admin: usuários"],
            sections);
        var used = Operations(document)
            .Select(o => o.Operation.GetProperty("tags")[0].GetString()).Distinct().Order().ToList();
        Assert.Equal(sections.Order().ToList(), used);
    }

    [Fact]
    public async Task Respostas_anunciam_os_tipos_de_conteudo_que_a_api_devolve()
    {
        var wrong = new List<string>();
        foreach (var (route, operation) in Operations(await DocumentAsync()))
        {
            foreach (var response in operation.GetProperty("responses").EnumerateObject())
            {
                var types = response.Value.TryGetProperty("content", out var content)
                    ? content.EnumerateObject().Select(c => c.Name).ToArray()
                    : [];
                var isError = int.Parse(response.Name) >= 400;
                // Erro é sempre problem+json. Sucesso com corpo descrito é sempre JSON.
                var ok = isError
                    ? types is ["application/problem+json"]
                    : types is [] or ["application/json"];
                if (!ok)
                    wrong.Add($"{route} {response.Name} [{string.Join(", ", types)}]");
            }
        }

        Assert.True(wrong.Count == 0, "Tipo de conteúdo incorreto: " + string.Join("; ", wrong));
    }

    [Fact]
    public async Task Exemplo_de_erro_mostra_os_campos_que_a_api_acrescenta()
    {
        var problem = (await DocumentAsync()).GetProperty("components").GetProperty("schemas")
            .GetProperty("ProblemDetails");

        var properties = problem.GetProperty("properties");
        Assert.True(properties.TryGetProperty("code", out _), "sem code");
        Assert.True(properties.TryGetProperty("correlationId", out _), "sem correlationId");
        Assert.True(properties.TryGetProperty("traceId", out _), "sem traceId");
        // Sem isso, a tela inventa campos "additionalProp1" no exemplo.
        Assert.False(problem.GetProperty("additionalProperties").GetBoolean());
    }

    [Theory]
    [InlineData("PreRegisterRequest", "password")]
    [InlineData("LoginRequest", "email")]
    [InlineData("GameRequest", "supplier")]
    [InlineData("PromotionRequest", "discountPercent")]
    [InlineData("AdminCreateUserRequest", "role")]
    [InlineData("ProfileUpdateRequest", "name")]
    [InlineData("UserRoleRequest", "role")]
    public async Task Corpos_de_requisicao_tem_exemplo_preenchido(string schema, string property)
    {
        var definition = (await DocumentAsync()).GetProperty("components").GetProperty("schemas").GetProperty(schema);

        Assert.True(definition.TryGetProperty("example", out var example), $"{schema} sem exemplo");
        Assert.True(example.TryGetProperty(property, out _), $"o exemplo de {schema} não tem {property}");
    }
}
