using Moq;
using TheThroneOfGames.Application.Identidade;
using TheThroneOfGames.Domain.Identidade;

namespace TheThroneOfGames.Application.Tests.Identidade;

[TestClass]
public class AdminSeederTests
{
    private const string EmailDoAdmin = "admin@fcg.test";
    private const string SenhaDoAdmin = "Adm1n!Teste#Local";

    private readonly Mock<IUsuarioRepository> _usuarios = new();
    private readonly EventosPublicados _eventos = new();

    private AdminSeeder Seeder() => new(_usuarios.Object, new HasherDeTeste(), _eventos, new RelogioFixo());

    private void JaExiste(PerfilDeAcesso perfil)
    {
        var usuario = Usuario.CadastrarPorAdmin("Alguém", Email.Criar(EmailDoAdmin).Value, "hash", perfil,
            RelogioFixo.Agora).Value;
        _usuarios.Setup(r => r.ObterPorEmailAsync(usuario.Email, It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
    }

    private void NadaFoiGravado() =>
        _usuarios.Verify(r => r.AdicionarAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()), Times.Never);

    [TestMethod]
    [DataRow(null, SenhaDoAdmin)]
    [DataRow(EmailDoAdmin, null)]
    [DataRow("", "")]
    public async Task Seed_SemEmailOuSenha_NaoFazNada(string? email, string? senha)
    {
        Assert.AreEqual(AdminSeedResult.NotConfigured, await Seeder().SeedAsync("Admin", email, senha));
        NadaFoiGravado();
    }

    [TestMethod]
    public async Task Seed_ComEmailLivre_CriaAdminAtivo()
    {
        Usuario? gravado = null;
        _usuarios.Setup(r => r.AdicionarAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()))
            .Callback<Usuario, CancellationToken>((u, _) => gravado = u);

        var resultado = await Seeder().SeedAsync("Root", EmailDoAdmin, SenhaDoAdmin);

        Assert.AreEqual(AdminSeedResult.Created, resultado);
        Assert.AreEqual(PerfilDeAcesso.Administrador, gravado!.Perfil);
        Assert.AreEqual(SituacaoDaConta.Ativa, gravado.Situacao);
        Assert.AreEqual("hash:" + SenhaDoAdmin, gravado.SenhaHash);
        CollectionAssert.AreEqual(new[] { "AdministradorInicialCriado" }, _eventos.Tipos.ToArray());
    }

    [TestMethod]
    [DataRow(PerfilDeAcesso.Usuario, AdminSeedResult.EmailBelongsToRegularUser)]
    [DataRow(PerfilDeAcesso.Administrador, AdminSeedResult.AlreadyExists)]
    public async Task Seed_ComEmailJaCadastrado_NaoPromoveNemDuplica(PerfilDeAcesso perfil, AdminSeedResult esperado)
    {
        JaExiste(perfil);

        Assert.AreEqual(esperado, await Seeder().SeedAsync("Root", EmailDoAdmin, SenhaDoAdmin));
        NadaFoiGravado();
        _usuarios.Verify(r => r.AtualizarAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    [DataRow(EmailDoAdmin, "12345678")]
    [DataRow("sem-arroba", SenhaDoAdmin)]
    public async Task Seed_ComConfiguracaoInvalida_ImpedeOStartup(string email, string senha)
    {
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => Seeder().SeedAsync("Root", email, senha));
        NadaFoiGravado();
    }
}
