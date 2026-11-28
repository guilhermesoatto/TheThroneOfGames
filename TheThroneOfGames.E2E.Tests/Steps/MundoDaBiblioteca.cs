using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TheThroneOfGames.Application.Abstractions;
using TheThroneOfGames.Domain.Shared;
using Xunit;

namespace TheThroneOfGames.E2E.Tests.Steps;

/// <summary>
/// Estado de um cenário: uma API em memória só dele, com relógio parado e os eventos publicados.
/// O Reqnroll cria uma instância por cenário e a descarta no final.
/// </summary>
public sealed class MundoDaBiblioteca : IDisposable
{
    private readonly CustomWebApplicationFactory _fabrica = new();
    private readonly Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> _host;
    private HttpClient? _admin;

    public MundoDaBiblioteca()
    {
        _host = _fabrica.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Relogio);
            services.AddSingleton<IPublicadorDeEventos>(Eventos);
        }));
    }

    public RelogioParado Relogio { get; } = new();
    public EventosCapturados Eventos { get; } = new();

    /// <summary>Cliente autenticado do usuário do cenário.</summary>
    public HttpClient Usuario { get; set; } = null!;

    public Dictionary<string, Guid> Jogos { get; } = [];
    public string UltimoJogo { get; set; } = string.Empty;
    public Guid UltimaPromocao { get; set; }
    public HttpResponseMessage UltimaAquisicao { get; set; } = null!;
    public IReadOnlyList<JsonElement> UltimaLista { get; set; } = [];

    public HttpClient NovoCliente() =>
        _host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    public async Task<HttpClient> AdminAsync()
    {
        if (_admin is null)
        {
            _admin = NovoCliente();
            await _admin.AuthenticateAsync(TestAccounts.AdminEmail, TestAccounts.AdminPassword);
        }

        return _admin;
    }

    public async Task<HttpClient> NovoUsuarioAtivoAsync()
    {
        var cliente = NovoCliente();
        var email = TestAccounts.NewEmail();
        await cliente.CreateActiveUserAsync(email);
        await cliente.AuthenticateAsync(email, TestAccounts.UserPassword);
        return cliente;
    }

    public async Task CadastrarJogoAsync(string nome, decimal preco, string genero = "Aventura",
        string? fornecedor = null)
    {
        var admin = await AdminAsync();
        var resposta = await admin.PostAsJsonAsync("/api/admin/game",
            new { name = nome, genre = genero, price = preco, supplier = fornecedor });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        Jogos[nome] = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    public async Task CriarPromocaoAsync(int desconto, DateTimeOffset inicio, DateTimeOffset fim,
        string[]? categorias = null, string[]? fornecedores = null, string[]? jogos = null)
    {
        var admin = await AdminAsync();
        var resposta = await admin.PostAsJsonAsync("/api/admin/promotion", new
        {
            title = "Promoção do cenário",
            discountPercent = desconto,
            startsAt = inicio,
            endsAt = fim,
            categories = categorias,
            suppliers = fornecedores,
            gameIds = jogos?.Select(nome => Jogos[nome]).ToArray()
        });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        UltimaPromocao = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    public static async Task<IReadOnlyList<JsonElement>> LerListaAsync(HttpClient cliente, string url)
    {
        var resposta = await cliente.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        // listas paginadas vêm em "items"; a biblioteca é uma lista simples
        var itens = corpo.ValueKind == JsonValueKind.Array ? corpo : corpo.GetProperty("items");
        return itens.EnumerateArray().ToList();
    }

    public void Dispose()
    {
        _host.Dispose();
        _fabrica.Dispose();
    }

    /// <summary>
    /// Parado no instante em que o cenário começa. Parte da hora real para o JWT emitido
    /// continuar válido.
    /// </summary>
    public sealed class RelogioParado : TimeProvider
    {
        private readonly DateTimeOffset _agora = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => _agora;
    }

    public sealed class EventosCapturados : IPublicadorDeEventos
    {
        private readonly List<DomainEvent> _eventos = [];

        public IEnumerable<string> Tipos => _eventos.Select(e => e.EventType);

        public Task PublicarAsync(IReadOnlyList<DomainEvent> eventos, CancellationToken ct = default)
        {
            _eventos.AddRange(eventos);
            return Task.CompletedTask;
        }
    }
}
