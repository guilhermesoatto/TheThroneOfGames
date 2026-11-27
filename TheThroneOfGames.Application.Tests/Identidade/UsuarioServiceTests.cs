using Moq;
using TheThroneOfGames.Application.Identidade;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Application.Tests.Identidade;

[TestClass]
public class UsuarioServiceTests
{
    private const string Senha = "Str0ng!Pass";

    private readonly Mock<IUsuarioRepository> _usuarios = new();
    private readonly EventosPublicados _eventos = new();

    private UsuarioService Servico() => new(_usuarios.Object, new HasherDeTeste(), _eventos, new RelogioFixo());

    private Usuario Existente(string email = "alice@fcg.test", bool ativo = true)
    {
        var usuario = Usuario.PreCadastrar("Alice", Email.Criar(email).Value, "hash:" + Senha, "tok",
            RelogioFixo.Agora).Value;
        if (ativo) usuario.Ativar("tok", RelogioFixo.Agora);
        usuario.RetirarEventos();

        _usuarios.Setup(r => r.ObterPorIdAsync(usuario.Id, It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        _usuarios.Setup(r => r.ObterPorEmailAsync(usuario.Email, It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        return usuario;
    }

    private void NadaFoiGravado()
    {
        _usuarios.Verify(r => r.AdicionarAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()), Times.Never);
        _usuarios.Verify(r => r.AtualizarAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.AreEqual(0, _eventos.Tipos.Count);
    }

    [TestMethod]
    public async Task PreCadastrar_DeveGravarContaPendenteComHashEPublicarOEvento()
    {
        Usuario? gravado = null;
        _usuarios.Setup(r => r.AdicionarAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()))
            .Callback<Usuario, CancellationToken>((u, _) => gravado = u);

        var token = (await Servico().PreCadastrarAsync("Alice", " Alice@FCG.test ", Senha)).Value;

        Assert.IsNotNull(gravado);
        Assert.AreEqual("alice@fcg.test", gravado!.Email.Valor);
        Assert.AreEqual(PerfilDeAcesso.Usuario, gravado.Perfil);
        Assert.AreEqual(SituacaoDaConta.Pendente, gravado.Situacao);
        Assert.AreEqual("hash:" + Senha, gravado.SenhaHash);
        Assert.AreEqual(token, gravado.TokenDeAtivacao);
        CollectionAssert.AreEqual(new[] { "UsuarioPreCadastrado" }, _eventos.Tipos.ToArray());
    }

    [TestMethod]
    [DataRow("sem-arroba", Senha, "email.invalido")]
    [DataRow("a@fcg.test", "fraca", "senha.fraca")]
    public async Task PreCadastrar_ComDadoInvalido_NaoDeveGravar(string email, string senha, string codigo)
    {
        var resultado = await Servico().PreCadastrarAsync("Alice", email, senha);

        Assert.AreEqual(codigo, resultado.Error.Code);
        NadaFoiGravado();
    }

    [TestMethod]
    public async Task PreCadastrar_ComEmailEmUso_DeveRecusar()
    {
        Existente();

        var resultado = await Servico().PreCadastrarAsync("Outra", "ALICE@fcg.test", Senha);

        Assert.AreEqual(Usuario.EmailEmUso, resultado.Error);
        NadaFoiGravado();
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow(null)]
    public async Task Ativar_SemToken_NaoDeveNemConsultarORepositorio(string? token)
    {
        var resultado = await Servico().AtivarAsync(token);

        Assert.AreEqual(Usuario.TokenInvalido, resultado.Error);
        _usuarios.Verify(r => r.ObterPorTokenDeAtivacaoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [TestMethod]
    public async Task Ativar_ComTokenValido_DeveGravarEPublicar()
    {
        var usuario = Existente(ativo: false);
        _usuarios.Setup(r => r.ObterPorTokenDeAtivacaoAsync("tok", It.IsAny<CancellationToken>())).ReturnsAsync(usuario);

        var resultado = await Servico().AtivarAsync("tok");

        Assert.IsTrue(resultado.IsSuccess);
        _usuarios.Verify(r => r.AtualizarAsync(usuario, It.IsAny<CancellationToken>()), Times.Once);
        CollectionAssert.AreEqual(new[] { "UsuarioAtivado" }, _eventos.Tipos.ToArray());
    }

    [TestMethod]
    public async Task Autenticar_ComCredenciaisCertas_DeveDevolverOUsuario()
    {
        var usuario = Existente();

        var resultado = await Servico().AutenticarAsync("ALICE@fcg.test", Senha);

        Assert.AreSame(usuario, resultado.Value);
        CollectionAssert.AreEqual(new[] { "AcessoConcedido" }, _eventos.Tipos.ToArray());
    }

    [TestMethod]
    [DataRow("ninguem@fcg.test", Senha)]
    [DataRow("alice@fcg.test", "errada")]
    [DataRow("formato-invalido", Senha)]
    public async Task Autenticar_ComCredenciaisErradas_DeveNegarSempreIgual(string email, string senha)
    {
        Existente();

        var resultado = await Servico().AutenticarAsync(email, senha);

        Assert.AreEqual(Usuario.AcessoNegado, resultado.Error);
        Assert.AreEqual(0, _eventos.Tipos.Count);
    }

    [TestMethod]
    public async Task AtualizarPerfil_ComEmailDeOutraConta_NaoDeveAlterar()
    {
        var alice = Existente();
        Existente("bob@fcg.test");

        var resultado = await Servico().AtualizarPerfilAsync(alice.Id, "Alice", "bob@fcg.test");

        Assert.AreEqual(Usuario.EmailEmUso, resultado.Error);
        Assert.AreEqual("alice@fcg.test", alice.Email.Valor);
        NadaFoiGravado();
    }

    [TestMethod]
    public async Task AlterarPerfilDeAcesso_ComPapelDesconhecido_DeveRecusar()
    {
        var alice = Existente();

        var resultado = await Servico().AlterarPerfilDeAcessoAsync(Guid.NewGuid(), alice.Id, "Root");

        Assert.IsInstanceOfType<ValidationError>(resultado.Error);
        NadaFoiGravado();
    }

    [TestMethod]
    public async Task Desativar_APropriaConta_DeveRecusarSemGravar() // R14
    {
        var admin = Existente();

        var resultado = await Servico().DesativarAsync(admin.Id, admin.Id);

        Assert.IsInstanceOfType<ForbiddenError>(resultado.Error);
        NadaFoiGravado();
    }

    [TestMethod]
    public async Task OperacoesComUsuarioInexistente_DevemDevolverNaoEncontrado()
    {
        var servico = Servico();
        var id = Guid.NewGuid();

        Assert.AreEqual(Usuario.NaoEncontrado, (await servico.ObterAsync(id)).Error);
        Assert.AreEqual(Usuario.NaoEncontrado, (await servico.ReativarAsync(id)).Error);
        Assert.AreEqual(Usuario.NaoEncontrado, (await servico.DesativarAsync(Guid.NewGuid(), id)).Error);
    }
}
