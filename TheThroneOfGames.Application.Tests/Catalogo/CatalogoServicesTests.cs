using Moq;
using TheThroneOfGames.Application.Catalogo;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Application.Tests.Catalogo;

[TestClass]
public class JogoServiceTests
{
    private readonly Mock<IJogoRepository> _jogos = new();
    private readonly EventosPublicados _eventos = new();

    private JogoService Servico() => new(_jogos.Object, _eventos, new RelogioFixo());

    private static DadosDoJogo Dados(string nome = "Cavaleiros do Código") => new(nome, "RPG", null, null, 100m);

    private Jogo Existente()
    {
        var jogo = Jogo.Cadastrar(Dados(), RelogioFixo.Agora).Value;
        jogo.RetirarEventos();
        _jogos.Setup(r => r.ObterPorIdAsync(jogo.Id, It.IsAny<CancellationToken>())).ReturnsAsync(jogo);
        return jogo;
    }

    private void NomeEstaEmUso() =>
        _jogos.Setup(r => r.ExisteOutroComNomeAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

    [TestMethod]
    public async Task Cadastrar_DeveGravarEPublicar()
    {
        var resultado = await Servico().CadastrarAsync(Dados());

        Assert.IsTrue(resultado.IsSuccess);
        _jogos.Verify(r => r.AdicionarAsync(resultado.Value, It.IsAny<CancellationToken>()), Times.Once);
        CollectionAssert.AreEqual(new[] { "JogoCadastrado" }, _eventos.Tipos.ToArray());
    }

    [TestMethod]
    public async Task Cadastrar_ComNomeEmUso_DeveRecusar() // R8
    {
        NomeEstaEmUso();

        var resultado = await Servico().CadastrarAsync(Dados());

        Assert.AreEqual(Jogo.NomeEmUso, resultado.Error);
        _jogos.Verify(r => r.AdicionarAsync(It.IsAny<Jogo>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task Atualizar_ComNomeEmUso_NaoDeveAlterarAEntidade()
    {
        var jogo = Existente();
        NomeEstaEmUso();

        var resultado = await Servico().AtualizarAsync(jogo.Id, Dados("Outro"));

        Assert.AreEqual(Jogo.NomeEmUso, resultado.Error);
        Assert.AreEqual("Cavaleiros do Código", jogo.Nome);
        _jogos.Verify(r => r.AtualizarAsync(It.IsAny<Jogo>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task IndisponibilizarEDisponibilizar_DevemGravarEPublicar() // R5 e R17
    {
        var jogo = Existente();
        var servico = Servico();

        await servico.IndisponibilizarAsync(jogo.Id);
        Assert.IsFalse(jogo.Disponivel);
        await servico.DisponibilizarAsync(jogo.Id);

        Assert.IsTrue(jogo.Disponivel);
        _jogos.Verify(r => r.AtualizarAsync(jogo, It.IsAny<CancellationToken>()), Times.Exactly(2));
        CollectionAssert.AreEqual(new[] { "JogoIndisponibilizado", "JogoDisponibilizado" }, _eventos.Tipos.ToArray());
    }

    [TestMethod]
    public async Task OperacoesComJogoInexistente_DevemDevolverNaoEncontrado()
    {
        var servico = Servico();

        Assert.AreEqual(Jogo.NaoEncontrado, (await servico.ObterAsync(Guid.NewGuid())).Error);
        Assert.AreEqual(Jogo.NaoEncontrado, (await servico.IndisponibilizarAsync(Guid.NewGuid())).Error);
        Assert.AreEqual(Jogo.NaoEncontrado, (await servico.AtualizarAsync(Guid.NewGuid(), Dados())).Error);
    }
}

[TestClass]
public class PromocaoServiceTests
{
    private readonly Mock<IPromocaoRepository> _promocoes = new();
    private readonly Mock<IJogoRepository> _jogos = new();
    private readonly EventosPublicados _eventos = new();

    private PromocaoService Servico() => new(_promocoes.Object, _jogos.Object, _eventos, new RelogioFixo());

    private static DadosDaPromocao Dados(Guid[]? jogos = null) => new("Semana do RPG", null, 20,
        RelogioFixo.Agora.AddDays(-1), RelogioFixo.Agora.AddDays(1), ["RPG"], null, jogos);

    [TestMethod]
    public async Task Criar_ComJogoInexistenteNaLista_DeveRecusar() // R6
    {
        _jogos.Setup(r => r.ObterPorIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var resultado = await Servico().CriarAsync(Dados([Guid.NewGuid()]));

        Assert.AreEqual("promocao.jogo_inexistente", resultado.Error.Code);
        _promocoes.Verify(r => r.AdicionarAsync(It.IsAny<Promocao>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task Criar_SoComCategoria_DeveGravarSemConsultarJogos()
    {
        var resultado = await Servico().CriarAsync(Dados());

        Assert.IsTrue(resultado.IsSuccess);
        _promocoes.Verify(r => r.AdicionarAsync(resultado.Value, It.IsAny<CancellationToken>()), Times.Once);
        _jogos.VerifyNoOtherCalls();
        CollectionAssert.AreEqual(new[] { "PromocaoCriada" }, _eventos.Tipos.ToArray());
    }

    [TestMethod]
    public async Task Encerrar_DuasVezes_DeveRecusarASegunda() // R16
    {
        var promocao = Promocao.Criar(Dados(), RelogioFixo.Agora).Value;
        _promocoes.Setup(r => r.ObterPorIdAsync(promocao.Id, It.IsAny<CancellationToken>())).ReturnsAsync(promocao);
        var servico = Servico();

        var primeira = await servico.EncerrarAsync(promocao.Id);
        var segunda = await servico.EncerrarAsync(promocao.Id);

        Assert.IsTrue(primeira.IsSuccess);
        Assert.IsInstanceOfType<ConflictError>(segunda.Error);
        _promocoes.Verify(r => r.AtualizarAsync(promocao, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task OperacoesComPromocaoInexistente_DevemDevolverNaoEncontrada()
    {
        var servico = Servico();

        Assert.AreEqual(Promocao.NaoEncontrada, (await servico.AlterarAsync(Guid.NewGuid(), Dados())).Error);
        Assert.AreEqual(Promocao.NaoEncontrada, (await servico.EncerrarAsync(Guid.NewGuid())).Error);
    }
}
