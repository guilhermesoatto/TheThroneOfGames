using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Reqnroll;
using Xunit;

namespace TheThroneOfGames.E2E.Tests.Steps;

/// <summary>Passos de Features/Biblioteca.feature, executados pelo contrato HTTP.</summary>
[Binding]
public sealed class BibliotecaSteps(MundoDaBiblioteca mundo)
{
    private static decimal Valor(string texto) => decimal.Parse(texto, CultureInfo.GetCultureInfo("pt-BR"));

    private DateTimeOffset Agora => mundo.Relogio.GetUtcNow();

    // ---- usuários -----------------------------------------------------------

    [Given(@"^um usuário com a conta ativa$")]
    public async Task UmUsuarioComAContaAtiva() => mundo.Usuario = await mundo.NovoUsuarioAtivoAsync();

    [Given(@"^um administrador com a conta ativa$")]
    public Task UmAdministradorComAContaAtiva() => mundo.AdminAsync();

    // ---- jogos --------------------------------------------------------------

    [Given(@"^o jogo ""([^""]*)"" disponível no catálogo por ([\d,]+)$")]
    public Task OJogoDisponivel(string nome, string preco) => mundo.CadastrarJogoAsync(nome, Valor(preco));

    [Given(@"^o jogo ""([^""]*)"" de categoria ""([^""]*)"" disponível no catálogo por ([\d,]+)$")]
    public Task OJogoDeCategoria(string nome, string categoria, string preco) =>
        mundo.CadastrarJogoAsync(nome, Valor(preco), genero: categoria);

    [Given(@"^o jogo ""([^""]*)"" do fornecedor ""([^""]*)"" disponível no catálogo por ([\d,]+)$")]
    public Task OJogoDoFornecedor(string nome, string fornecedor, string preco) =>
        mundo.CadastrarJogoAsync(nome, Valor(preco), fornecedor: fornecedor);

    [Given(@"^depois disso o jogo ""([^""]*)"" de categoria ""([^""]*)"" é cadastrado por ([\d,]+)$")]
    public Task DepoisDissoOJogoECadastrado(string nome, string categoria, string preco) =>
        mundo.CadastrarJogoAsync(nome, Valor(preco), genero: categoria);

    [Given(@"^que o jogo ""([^""]*)"" foi indisponibilizado$")]
    [When(@"^o administrador indisponibiliza o jogo ""([^""]*)""$")]
    public async Task OJogoEIndisponibilizado(string nome)
    {
        var admin = await mundo.AdminAsync();
        var resposta = await admin.DeleteAsync($"/api/admin/game/{mundo.Jogos[nome]}");
        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
    }

    [When(@"^o administrador altera o preço do jogo ""([^""]*)"" para ([\d,]+)$")]
    public async Task OAdministradorAlteraOPreco(string nome, string preco)
    {
        var admin = await mundo.AdminAsync();
        var resposta = await admin.PutAsJsonAsync($"/api/admin/game/{mundo.Jogos[nome]}",
            new { name = nome, genre = "Aventura", price = Valor(preco) });
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    // ---- promoções ----------------------------------------------------------

    [Given(@"^uma promoção vigente de (\d+)% para o jogo ""([^""]*)""$")]
    public Task PromocaoVigenteParaOJogo(int desconto, string jogo) =>
        mundo.CriarPromocaoAsync(desconto, Agora.AddDays(-1), Agora.AddDays(1), jogos: [jogo]);

    [Given(@"^uma promoção vigente de (\d+)% para a categoria ""([^""]*)""$")]
    public Task PromocaoVigenteParaACategoria(int desconto, string categoria) =>
        mundo.CriarPromocaoAsync(desconto, Agora.AddDays(-1), Agora.AddDays(1), categorias: [categoria]);

    [Given(@"^uma promoção vigente de (\d+)% para o fornecedor ""([^""]*)""$")]
    public Task PromocaoVigenteParaOFornecedor(int desconto, string fornecedor) =>
        mundo.CriarPromocaoAsync(desconto, Agora.AddDays(-1), Agora.AddDays(1), fornecedores: [fornecedor]);

    [Given(@"^uma promoção vigente de (\d+)% para a categoria ""([^""]*)"", o fornecedor ""([^""]*)"" e o jogo ""([^""]*)""$")]
    public Task PromocaoComAlvosMisturados(int desconto, string categoria, string fornecedor, string jogo) =>
        mundo.CriarPromocaoAsync(desconto, Agora.AddDays(-1), Agora.AddDays(1),
            [categoria], [fornecedor], [jogo]);

    [Given(@"^uma promoção de (\d+)% para o jogo ""([^""]*)"" que (.+)$")]
    public Task PromocaoEmUmMomento(int desconto, string jogo, string momento)
    {
        var (inicio, fim) = momento switch
        {
            "ainda não começou" => (Agora.AddDays(1), Agora.AddDays(2)),
            "começa exatamente agora" => (Agora, Agora.AddDays(1)),
            "termina exatamente agora" => (Agora.AddDays(-1), Agora),
            "já terminou" => (Agora.AddDays(-2), Agora.AddDays(-1)),
            _ => throw new ArgumentException($"Momento desconhecido: {momento}", nameof(momento))
        };
        return mundo.CriarPromocaoAsync(desconto, inicio, fim, jogos: [jogo]);
    }

    [When(@"^o administrador encerra a promoção$")]
    public async Task OAdministradorEncerraAPromocao()
    {
        var admin = await mundo.AdminAsync();
        var resposta = await admin.DeleteAsync($"/api/admin/promotion/{mundo.UltimaPromocao}");
        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
    }

    // ---- aquisição ----------------------------------------------------------

    private async Task AdquirirAsync(HttpClient cliente, Guid jogoId) =>
        mundo.UltimaAquisicao = await cliente.PostAsync($"/api/library/{jogoId}", content: null);

    [When(@"^o usuário adquire o jogo ""([^""]*)""$")]
    public Task OUsuarioAdquire(string nome)
    {
        mundo.UltimoJogo = nome;
        return AdquirirAsync(mundo.Usuario, mundo.Jogos[nome]);
    }

    [Given(@"^que o usuário já adquiriu o jogo ""([^""]*)""$")]
    public async Task OUsuarioJaAdquiriu(string nome)
    {
        await OUsuarioAdquire(nome);
        Assert.Equal(HttpStatusCode.Created, mundo.UltimaAquisicao.StatusCode);
    }

    [Given(@"^que outro usuário adquiriu o jogo ""([^""]*)""$")]
    public async Task OutroUsuarioAdquiriu(string nome)
    {
        await AdquirirAsync(await mundo.NovoUsuarioAtivoAsync(), mundo.Jogos[nome]);
        Assert.Equal(HttpStatusCode.Created, mundo.UltimaAquisicao.StatusCode);
    }

    [When(@"^o administrador tenta adquirir o jogo ""([^""]*)""$")]
    public async Task OAdministradorTentaAdquirir(string nome) =>
        await AdquirirAsync(await mundo.AdminAsync(), mundo.Jogos[nome]);

    [When(@"^o usuário adquire um jogo que não existe$")]
    public Task OUsuarioAdquireUmJogoInexistente() => AdquirirAsync(mundo.Usuario, Guid.NewGuid());

    // ---- consultas ----------------------------------------------------------

    private Task<IReadOnlyList<JsonElement>> BibliotecaAsync() =>
        MundoDaBiblioteca.LerListaAsync(mundo.Usuario, "/api/library");

    [When(@"^o usuário consulta a própria biblioteca$")]
    public async Task OUsuarioConsultaABiblioteca() => mundo.UltimaLista = await BibliotecaAsync();

    [When(@"^o usuário consulta os jogos disponíveis para aquisição$")]
    public async Task OUsuarioConsultaOsDisponiveis() =>
        mundo.UltimaLista = await MundoDaBiblioteca.LerListaAsync(mundo.Usuario, "/api/library/available?pageSize=100");

    // ---- verificações -------------------------------------------------------

    [Then(@"^o jogo aparece na biblioteca com o preço pago de ([\d,]+)$")]
    public async Task OJogoApareceComOPrecoPago(string preco)
    {
        var item = (await BibliotecaAsync())
            .Single(i => i.GetProperty("gameId").GetGuid() == mundo.Jogos[mundo.UltimoJogo]);
        Assert.Equal(Valor(preco), item.GetProperty("pricePaid").GetDecimal());
    }

    [Then(@"^o evento ""([^""]*)"" é registrado$")]
    public void OEventoERegistrado(string tipo) => Assert.Contains(tipo, mundo.Eventos.Tipos);

    private async Task ARecusaE(HttpStatusCode status, string codigo)
    {
        Assert.Equal(status, mundo.UltimaAquisicao.StatusCode);
        var problema = await mundo.UltimaAquisicao.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(codigo, problema.GetProperty("code").GetString());
    }

    [Then(@"^a aquisição é recusada porque o jogo já está na biblioteca$")]
    public Task RecusadaPorRepeticao() => ARecusaE(HttpStatusCode.Conflict, "biblioteca.jogo_ja_adquirido");

    [Then(@"^a aquisição é recusada porque o jogo está indisponível$")]
    public Task RecusadaPorIndisponibilidade() => ARecusaE(HttpStatusCode.Conflict, "biblioteca.jogo_indisponivel");

    [Then(@"^a aquisição é recusada porque o jogo não foi encontrado$")]
    public Task RecusadaPorInexistencia() => ARecusaE(HttpStatusCode.NotFound, "jogo.nao_encontrado");

    [Then(@"^a aquisição é recusada porque o perfil Administrador não adquire jogos$")]
    public Task RecusadaPorSerAdministrador() =>
        ARecusaE(HttpStatusCode.Forbidden, "biblioteca.administrador_nao_adquire");

    [Then(@"^a biblioteca continua com (\d+) jogo$")]
    public async Task ABibliotecaContinuaCom(int quantidade) => Assert.Equal(quantidade, (await BibliotecaAsync()).Count);

    [Then(@"^o jogo continua na biblioteca do usuário$")]
    public async Task OJogoContinuaNaBiblioteca() =>
        Assert.Contains(await BibliotecaAsync(), i => i.GetProperty("gameId").GetGuid() == mundo.Jogos[mundo.UltimoJogo]);

    [Then(@"^o jogo não aparece no catálogo$")]
    public async Task OJogoNaoApareceNoCatalogo()
    {
        var catalogo = await MundoDaBiblioteca.LerListaAsync(mundo.Usuario, "/api/game?pageSize=100");
        Assert.DoesNotContain(catalogo, j => j.GetProperty("id").GetGuid() == mundo.Jogos[mundo.UltimoJogo]);
    }

    [Then(@"^a lista contém ""([^""]*)""$")]
    public void AListaContem(string nome) =>
        Assert.Contains(mundo.UltimaLista, j => j.GetProperty("name").GetString() == nome);

    [Then(@"^a lista não contém ""([^""]*)""$")]
    public void AListaNaoContem(string nome) =>
        Assert.DoesNotContain(mundo.UltimaLista, j => j.GetProperty("name").GetString() == nome);

    [Then(@"^a biblioteca está vazia$")]
    public void ABibliotecaEstaVazia() => Assert.Empty(mundo.UltimaLista);
}
