using Microsoft.EntityFrameworkCore;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Infrastructure.Persistence;

namespace TheThroneOfGames.Infrastructure.Tests.Persistence;

/// <summary>
/// Ida e volta pelo EF Core InMemory: confere o mapeamento dos Value Objects sem precisar de
/// SQL Server. O que depende do banco fica nos testes de integração.
/// </summary>
[TestClass]
public class RepositoriosTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private readonly DbContextOptions<MainDbContext> _opcoes =
        new DbContextOptionsBuilder<MainDbContext>().UseInMemoryDatabase($"tests-{Guid.NewGuid()}").Options;

    private MainDbContext Contexto() => new(_opcoes);

    private static Jogo NovoJogo(string nome = "Elden Ring", decimal preco = 199.90m) =>
        Jogo.Cadastrar(new DadosDoJogo(nome, "RPG", "Estúdio Aurora", null, preco), Agora).Value;

    [TestMethod]
    public async Task Usuario_DeveVoltarComEmailEPerfil()
    {
        var usuario = Usuario.PreCadastrar("Geralt", Email.Criar("geralt@fcg.test").Value, "hash", "tok", Agora).Value;
        await using (var escrita = Contexto())
        {
            await new UsuarioRepository(escrita).AdicionarAsync(usuario);
        }

        await using var leitura = Contexto();
        var repositorio = new UsuarioRepository(leitura);
        var porEmail = await repositorio.ObterPorEmailAsync(Email.Criar("GERALT@fcg.test").Value);
        var porToken = await repositorio.ObterPorTokenDeAtivacaoAsync("tok");

        Assert.AreEqual(usuario.Id, porEmail!.Id);
        Assert.AreEqual(PerfilDeAcesso.Usuario, porEmail.Perfil);
        Assert.AreEqual(SituacaoDaConta.Pendente, porEmail.Situacao);
        Assert.AreEqual(usuario.Id, porToken!.Id);
        Assert.IsNull(await repositorio.ObterPorTokenDeAtivacaoAsync(""));
    }

    [TestMethod]
    public async Task Jogo_DeveVoltarComOPrecoEAcharONomeSemDiferenciarMaiusculas()
    {
        var jogo = NovoJogo();
        await using (var escrita = Contexto())
        {
            await new JogoRepository(escrita).AdicionarAsync(jogo);
        }

        await using var leitura = Contexto();
        var repositorio = new JogoRepository(leitura);
        var lido = await repositorio.ObterPorIdAsync(jogo.Id);

        Assert.AreEqual(199.90m, lido!.Preco.Valor);
        Assert.AreEqual("Estúdio Aurora", lido.Fornecedor);
        Assert.IsTrue(await repositorio.ExisteOutroComNomeAsync("ELDEN ring", Guid.NewGuid()));
        Assert.IsFalse(await repositorio.ExisteOutroComNomeAsync("Elden Ring", jogo.Id));
    }

    [TestMethod]
    public async Task Promocao_DeveVoltarComOAlvoEAparecerSoQuandoVigente()
    {
        var escolhido = Guid.NewGuid();
        var promocao = Promocao.Criar(new DadosDaPromocao("Semana", null, 25, Agora, Agora.AddDays(3),
            ["RPG"], ["Aurora"], [escolhido]), Agora).Value;
        await using (var escrita = Contexto())
        {
            await new PromocaoRepository(escrita).AdicionarAsync(promocao);
        }

        await using var leitura = Contexto();
        var repositorio = new PromocaoRepository(leitura);
        var lida = await repositorio.ObterPorIdAsync(promocao.Id);

        Assert.AreEqual(25, lida!.Desconto.Percentual);
        CollectionAssert.AreEqual(new[] { escolhido }, lida.Alvo.JogoIds.ToArray());
        CollectionAssert.AreEqual(new[] { "Aurora" }, lida.Alvo.Fornecedores.ToArray());
        Assert.AreEqual(1, (await repositorio.ListarVigentesAsync(Agora)).Count);
        Assert.AreEqual(0, (await repositorio.ListarVigentesAsync(Agora.AddDays(3))).Count);
    }

    [TestMethod]
    public async Task Biblioteca_DeveGravarSoOsItensNovosEVoltarComOPrecoPago()
    {
        var usuarioId = Guid.NewGuid();
        var jogo = NovoJogo(preco: 80m);
        await using (var escrita = Contexto())
        {
            var repositorio = new BibliotecaRepository(escrita);
            var biblioteca = await repositorio.ObterAsync(usuarioId);
            biblioteca.Adquirir(jogo, PoliticaDePreco.CalcularPrecoVigente(jogo, [], Agora),
                PerfilDeAcesso.Usuario, Agora);
            await repositorio.SalvarAsync(biblioteca);
            await repositorio.SalvarAsync(biblioteca); // salvar de novo não duplica
        }

        await using var leitura = Contexto();
        var lida = await new BibliotecaRepository(leitura).ObterAsync(usuarioId);

        Assert.AreEqual(1, lida.Itens.Count);
        Assert.AreEqual(80m, lida.Itens[0].PrecoPago.Valor);
        Assert.IsTrue(lida.Possui(jogo.Id));
    }
}
