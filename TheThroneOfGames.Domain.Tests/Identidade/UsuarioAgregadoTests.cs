using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Tests.Identidade;

[TestClass]
public class UsuarioAgregadoTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private const string Token = "token-de-ativacao";
    private readonly HasherDeTeste _hasher = new();

    private static Email Mail(string texto = "geralt@rivia.test") => Email.Criar(texto).Value;

    private static Usuario PreCadastrado() =>
        Usuario.PreCadastrar("Geralt", Mail(), "hash:Str0ng!Pass", Token, Agora).Value;

    private static Usuario Ativo()
    {
        var usuario = PreCadastrado();
        usuario.Ativar(Token, Agora);
        usuario.RetirarEventos();
        return usuario;
    }

    private static Usuario Admin() =>
        Usuario.CadastrarPorAdmin("Vesemir", Mail("vesemir@rivia.test"), "hash:x", PerfilDeAcesso.Administrador, Agora).Value;

    [TestMethod]
    public void PreCadastrar_DeveNascerPendenteESempreComPerfilUsuario() // R1
    {
        var usuario = PreCadastrado();

        Assert.AreEqual(PerfilDeAcesso.Usuario, usuario.Perfil);
        Assert.AreEqual(SituacaoDaConta.Pendente, usuario.Situacao);
        Assert.AreEqual(Token, usuario.TokenDeAtivacao);
        var evento = usuario.EventosPendentes.Single();
        Assert.IsInstanceOfType<UsuarioPreCadastradoEvent>(evento);
        Assert.IsFalse(evento.Payload.Values.Any(v => v.ToString()!.Contains('@')), "eventos não levam dados pessoais");
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void PreCadastrar_SemNome_DeveRecusar(string nome)
    {
        var resultado = Usuario.PreCadastrar(nome, Mail(), "hash", Token, Agora);

        Assert.IsInstanceOfType<ValidationError>(resultado.Error);
    }

    [TestMethod]
    public void Ativar_ComOTokenCerto_DeveAtivarEConsumirOToken() // R9
    {
        var usuario = PreCadastrado();

        var resultado = usuario.Ativar(Token, Agora);

        Assert.IsTrue(resultado.IsSuccess);
        Assert.AreEqual(SituacaoDaConta.Ativa, usuario.Situacao);
        Assert.IsNull(usuario.TokenDeAtivacao);
        Assert.IsInstanceOfType<UsuarioAtivadoEvent>(usuario.EventosPendentes[^1]);
        Assert.IsTrue(usuario.Ativar(Token, Agora).IsFailure, "o token é de uso único");
    }

    [TestMethod]
    [DataRow("outro-token")]
    [DataRow("")]
    [DataRow(null)]
    public void Ativar_ComTokenErrado_DeveRecusar(string? token)
    {
        var usuario = PreCadastrado();

        Assert.IsInstanceOfType<ValidationError>(usuario.Ativar(token, Agora).Error);
        Assert.AreEqual(SituacaoDaConta.Pendente, usuario.Situacao);
    }

    [TestMethod]
    public void Desativar_ContaPendente_DeveInvalidarOToken() // R9
    {
        var usuario = PreCadastrado();

        usuario.Desativar(Guid.NewGuid(), Agora);

        Assert.AreEqual(SituacaoDaConta.Desativada, usuario.Situacao);
        Assert.IsTrue(usuario.Ativar(Token, Agora).IsFailure);
    }

    [TestMethod]
    public void CadastrarPorAdmin_DeveNascerAtivaComOPerfilEscolhido() // R13
    {
        var usuario = Admin();

        Assert.AreEqual(SituacaoDaConta.Ativa, usuario.Situacao);
        Assert.AreEqual(PerfilDeAcesso.Administrador, usuario.Perfil);
        Assert.IsInstanceOfType<UsuarioCadastradoPeloAdminEvent>(usuario.EventosPendentes.Single());
    }

    [TestMethod]
    public void CriarAdministradorInicial_DeveNascerAtivoComoAdministrador()
    {
        var usuario = Usuario.CriarAdministradorInicial("Root", Mail(), "hash", Agora).Value;

        Assert.AreEqual(PerfilDeAcesso.Administrador, usuario.Perfil);
        Assert.AreEqual(SituacaoDaConta.Ativa, usuario.Situacao);
        Assert.IsInstanceOfType<AdministradorInicialCriadoEvent>(usuario.EventosPendentes.Single());
    }

    [TestMethod]
    public void Autenticar_ContaAtivaComASenhaCerta_DeveConcederAcesso()
    {
        var usuario = Ativo();

        var resultado = usuario.Autenticar("Str0ng!Pass", _hasher, Agora);

        Assert.IsTrue(resultado.IsSuccess);
        Assert.IsInstanceOfType<AcessoConcedidoEvent>(usuario.EventosPendentes.Single());
    }

    [TestMethod]
    public void Autenticar_ComSenhaErradaOuContaInativa_DeveNegarComAMesmaMensagem()
    {
        var senhaErrada = Ativo().Autenticar("errada", _hasher, Agora);
        var pendente = PreCadastrado().Autenticar("Str0ng!Pass", _hasher, Agora);

        Assert.IsInstanceOfType<UnauthorizedError>(senhaErrada.Error);
        Assert.AreEqual(senhaErrada.Error, pendente.Error, "a resposta não revela o motivo");
    }

    [TestMethod]
    public void AtualizarPerfil_DeveTrocarNomeEEmail()
    {
        var usuario = Ativo();

        var resultado = usuario.AtualizarPerfil("Lobo Branco", Mail("lobo@rivia.test"), Agora);

        Assert.IsTrue(resultado.IsSuccess);
        Assert.AreEqual("Lobo Branco", usuario.Nome);
        Assert.AreEqual("lobo@rivia.test", usuario.Email.Valor);
        Assert.IsInstanceOfType<PerfilAtualizadoEvent>(usuario.EventosPendentes.Single());
    }

    [TestMethod]
    public void AlterarPerfilDeAcesso_PorOutroAdmin_DevePromover()
    {
        var usuario = Ativo();

        var resultado = usuario.AlterarPerfilDeAcesso(PerfilDeAcesso.Administrador, Guid.NewGuid(), Agora);

        Assert.IsTrue(resultado.IsSuccess);
        Assert.AreEqual(PerfilDeAcesso.Administrador, usuario.Perfil);
        Assert.IsInstanceOfType<PerfilDeAcessoAlteradoEvent>(usuario.EventosPendentes.Single());
    }

    [TestMethod]
    public void AdminNaoRebaixaNemDesativaAPropriaConta() // R14
    {
        var admin = Admin();

        var rebaixar = admin.AlterarPerfilDeAcesso(PerfilDeAcesso.Usuario, admin.Id, Agora);
        var desativar = admin.Desativar(admin.Id, Agora);

        Assert.IsInstanceOfType<ForbiddenError>(rebaixar.Error);
        Assert.IsInstanceOfType<ForbiddenError>(desativar.Error);
        Assert.AreEqual(PerfilDeAcesso.Administrador, admin.Perfil);
        Assert.AreEqual(SituacaoDaConta.Ativa, admin.Situacao);
    }

    [TestMethod]
    public void DesativarEReativar_DevemRegistrarUmEventoPorMudanca() // R11
    {
        var usuario = Ativo();
        var admin = Guid.NewGuid();

        usuario.Desativar(admin, Agora);
        usuario.Desativar(admin, Agora);
        usuario.Reativar(Agora);
        usuario.Reativar(Agora);

        CollectionAssert.AreEqual(new[] { "UsuarioDesativado", "UsuarioReativado" },
            usuario.EventosPendentes.Select(e => e.EventType).ToArray());
        Assert.AreEqual(SituacaoDaConta.Ativa, usuario.Situacao);
    }

    [TestMethod]
    [DataRow("Admin", PerfilDeAcesso.Administrador)]
    [DataRow("User", PerfilDeAcesso.Usuario)]
    public void Perfil_DeveTerONomeDePapelUsadoNoJwtENoBanco(string papel, PerfilDeAcesso perfil)
    {
        Assert.IsTrue(PerfisDeAcesso.TentarLer(papel, out var lido));
        Assert.AreEqual(perfil, lido);
        Assert.AreEqual(papel, perfil.NomeDoPapel());
        Assert.IsFalse(PerfisDeAcesso.TentarLer("Root", out _));
    }

    private sealed class HasherDeTeste : ISenhaHasher
    {
        public string Gerar(Senha senha) => "hash:" + senha.Valor;
        public bool Verificar(string hash, string senhaInformada) => hash == "hash:" + senhaInformada;
    }
}
