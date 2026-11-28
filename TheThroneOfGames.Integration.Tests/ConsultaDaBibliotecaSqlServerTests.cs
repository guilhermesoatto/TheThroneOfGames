using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TheThroneOfGames.Application.Bibliotecas;
using TheThroneOfGames.Domain.Bibliotecas;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Infrastructure.Persistence;
using Xunit;

namespace TheThroneOfGames.Integration.Tests;

/// <summary>A consulta da biblioteca tem uma versão em EF Core e outra em Dapper, com o mesmo resultado.</summary>
[Collection(SqlServerCollection.Name)]
public sealed class ConsultaDaBibliotecaSqlServerTests(SqlServerFixture fixture)
{
    // Credenciais de teste: existem só no banco descartável desta suíte.
    private const string AdminEmail = "admin-consulta@fcg.test";
    private const string AdminPassword = "Adm1n!Consulta#Local";
    private const string SenhaDeTeste = "C0nsulta!Teste#Local";

    private static readonly DateTimeOffset Agora = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private static IConsultaDaBiblioteca Consulta(string versao, MainDbContext contexto) =>
        versao == "Dapper" ? new ConsultaDaBibliotecaDapper(contexto) : new ConsultaDaBibliotecaEf(contexto);

    private static Usuario NovoUsuario() => Usuario.PreCadastrar("Dona", Email.Criar($"{Guid.NewGuid():N}@fcg.test").Value,
        "hash-de-teste", Guid.NewGuid().ToString(), Agora).Value;

    private static Jogo NovoJogo(string genero, string? fornecedor, decimal preco) => Jogo.Cadastrar(
        new DadosDoJogo($"Jogo {Guid.NewGuid():N}", genero, fornecedor, null, preco), Agora).Value;

    /// <summary>
    /// Dois jogos da dona, um deles com promoção e outro já fora do catálogo, e um item de outra pessoa.
    /// </summary>
    private async Task<(Guid Dona, ItemDaBibliotecaLido[] Esperado)> SemearAsync()
    {
        var (dona, outra) = (NovoUsuario(), NovoUsuario());
        var comPromocao = NovoJogo("RPG", null, 199.99m);
        var retirado = NovoJogo("Corrida", "Estúdio Aurora", 0m);
        var promocaoId = Guid.NewGuid();

        await using var contexto = fixture.NewContext();
        var usuarios = new UsuarioRepository(contexto);
        await usuarios.AdicionarAsync(dona);
        await usuarios.AdicionarAsync(outra);
        var jogos = new JogoRepository(contexto);
        await jogos.AdicionarAsync(comPromocao);
        await jogos.AdicionarAsync(retirado);

        var bibliotecas = new BibliotecaRepository(contexto);
        var daDona = Biblioteca.Carregar(dona.Id, []);
        // Adquiridos fora da ordem de gravação, para a ordenação ficar à prova.
        daDona.Adquirir(comPromocao, new CotacaoDePreco(Preco.Criar(159.99m).Value, promocaoId, 20),
            PerfilDeAcesso.Usuario, Agora.AddMinutes(2));
        daDona.Adquirir(retirado, new CotacaoDePreco(retirado.Preco, null), PerfilDeAcesso.Usuario, Agora.AddMinutes(1));
        await bibliotecas.SalvarAsync(daDona);
        var daOutra = Biblioteca.Carregar(outra.Id, []);
        daOutra.Adquirir(comPromocao, new CotacaoDePreco(comPromocao.Preco, null), PerfilDeAcesso.Usuario, Agora);
        await bibliotecas.SalvarAsync(daOutra);

        retirado.Indisponibilizar(Agora);
        await jogos.AtualizarAsync(retirado);

        return (dona.Id,
        [
            new(retirado.Id, retirado.Nome, "Corrida", "Estúdio Aurora", 0m, null, Agora.AddMinutes(1).UtcDateTime, false),
            new(comPromocao.Id, comPromocao.Nome, "RPG", null, 159.99m, promocaoId, Agora.AddMinutes(2).UtcDateTime, true)
        ]);
    }

    [Theory]
    [InlineData("EF")]
    [InlineData("Dapper")]
    public async Task Traz_so_os_jogos_da_pessoa_na_ordem_de_aquisicao(string versao)
    {
        var (dona, esperado) = await SemearAsync();
        await using var contexto = fixture.NewContext();

        var itens = await Consulta(versao, contexto).ListarAsync(dona);

        Assert.Equal(esperado, itens);
    }

    [Theory]
    [InlineData("EF")]
    [InlineData("Dapper")]
    public async Task Biblioteca_vazia_devolve_lista_vazia(string versao)
    {
        await using var contexto = fixture.NewContext();

        Assert.Empty(await Consulta(versao, contexto).ListarAsync(Guid.NewGuid()));
    }

    private WebApplicationFactory<Program> Api(string? consulta) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Test");
            builder.UseSetting("ConnectionStrings:DefaultConnection", fixture.ConnectionString);
            builder.UseSetting("Jwt:Key", "integration-super-secret-signing-key-32-chars-min");
            builder.UseSetting("Jwt:Issuer", "TheThroneOfGamesAPI");
            builder.UseSetting("Jwt:Audience", "TheThroneOfGamesAPIUsers");
            builder.UseSetting("Seed:Admin:Name", "Admin Consulta");
            builder.UseSetting("Seed:Admin:Email", AdminEmail);
            builder.UseSetting("Seed:Admin:Password", AdminPassword);
            if (consulta is not null)
                builder.UseSetting("Biblioteca:Consulta", consulta);
        });

    [Theory]
    [InlineData(null, typeof(ConsultaDaBibliotecaEf))]
    [InlineData("ef", typeof(ConsultaDaBibliotecaEf))]
    [InlineData("Dapper", typeof(ConsultaDaBibliotecaDapper))]
    public void A_configuracao_escolhe_a_versao_e_o_padrao_e_o_EF(string? valor, Type esperada)
    {
        using var api = Api(valor);
        using var escopo = api.Services.CreateScope();

        Assert.IsType(esperada, escopo.ServiceProvider.GetRequiredService<IConsultaDaBiblioteca>());
    }

    [Fact]
    public void Valor_desconhecido_impede_a_API_de_subir()
    {
        using var api = Api("Mongo");

        var erro = Assert.ThrowsAny<Exception>(() => api.CreateClient());

        Assert.Contains("Biblioteca:Consulta", erro.ToString());
    }

    [Fact]
    public async Task Com_Dapper_a_rota_da_biblioteca_devolve_o_jogo_adquirido()
    {
        using var api = Api("Dapper");
        using var client = api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        async Task<JsonElement> Enviar(HttpMethod metodo, string rota, object? corpo, HttpStatusCode esperado,
            string? token = null)
        {
            using var pedido = new HttpRequestMessage(metodo, rota);
            if (corpo is not null) pedido.Content = JsonContent.Create(corpo);
            if (token is not null) pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var resposta = await client.SendAsync(pedido);
            Assert.Equal(esperado, resposta.StatusCode);
            return await resposta.Content.ReadFromJsonAsync<JsonElement>();
        }

        async Task<string> Entrar(string email, string senha) =>
            (await Enviar(HttpMethod.Post, "/api/usuario/login", new { email, password = senha }, HttpStatusCode.OK))
                .GetProperty("token").GetString()!;

        var admin = await Entrar(AdminEmail, AdminPassword);
        var email = $"{Guid.NewGuid():N}@fcg.test";
        await Enviar(HttpMethod.Post, "/api/admin/user-management",
            new { name = "Leitora", email, password = SenhaDeTeste, role = "User" }, HttpStatusCode.Created, admin);
        var jogo = await Enviar(HttpMethod.Post, "/api/admin/game",
            new { name = $"Jogo {Guid.NewGuid():N}", genre = "RPG", price = 149.9m }, HttpStatusCode.Created, admin);
        var leitora = await Entrar(email, SenhaDeTeste);
        var id = jogo.GetProperty("id").GetGuid();
        await Enviar(HttpMethod.Post, $"/api/library/{id}", null, HttpStatusCode.Created, leitora);

        var biblioteca = await Enviar(HttpMethod.Get, "/api/library", null, HttpStatusCode.OK, leitora);

        var item = Assert.Single(biblioteca.EnumerateArray());
        Assert.Equal(id, item.GetProperty("gameId").GetGuid());
        Assert.Equal(149.9m, item.GetProperty("pricePaid").GetDecimal());
        Assert.True(item.GetProperty("isAvailable").GetBoolean());
        Assert.EndsWith("Z", item.GetProperty("acquiredAt").GetString());
    }
}
