using Moq;
using TheThroneOfGames.Domain.Entities;
using TheThroneOfGames.Domain.Interfaces;

namespace TheThroneOfGames.Application.Tests.Services;

[TestClass]
public class AdminSeederTests
{
    private const string Email = "admin@fcg.test";
    private const string Password = "Adm1n!Teste#Local";

    private readonly Mock<IUsuarioRepository> _repo = new();
    private AdminSeeder CreateSut() => new(_repo.Object);

    [TestMethod]
    [DataRow(null, Password)]
    [DataRow(Email, null)]
    [DataRow("", "")]
    public async Task Seed_WithoutEmailOrPassword_ShouldDoNothing(string? email, string? password)
    {
        var result = await CreateSut().SeedAsync("Admin", email, password);

        Assert.AreEqual(AdminSeedResult.NotConfigured, result);
        _repo.Verify(r => r.AddAsync(It.IsAny<Usuario>()), Times.Never);
    }

    [TestMethod]
    public async Task Seed_WhenEmailIsFree_ShouldCreateActiveAdminWithHashedPassword()
    {
        Usuario? saved = null;
        _repo.Setup(r => r.AddAsync(It.IsAny<Usuario>()))
             .Callback<Usuario>(u => saved = u).Returns(Task.CompletedTask);

        var result = await CreateSut().SeedAsync("Root", Email, Password);

        Assert.AreEqual(AdminSeedResult.Created, result);
        Assert.IsNotNull(saved);
        Assert.AreEqual(Roles.Admin, saved!.Role);
        Assert.IsTrue(saved.IsActive);
        Assert.IsTrue(UsuarioService.VerifyPassword(saved.PasswordHash, Password));
    }

    [TestMethod]
    public async Task Seed_WhenEmailBelongsToRegularUser_ShouldNotPromoteIt()
    {
        var regular = new Usuario("Alguém", Email, "hash", Roles.User, "tok");
        _repo.Setup(r => r.GetByEmailAsync(Email)).ReturnsAsync(regular);

        var result = await CreateSut().SeedAsync("Root", Email, Password);

        Assert.AreEqual(AdminSeedResult.EmailBelongsToRegularUser, result);
        Assert.AreEqual(Roles.User, regular.Role);
        _repo.Verify(r => r.AddAsync(It.IsAny<Usuario>()), Times.Never);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Usuario>()), Times.Never);
    }

    [TestMethod]
    public async Task Seed_WhenAdminAlreadyExists_ShouldBeIdempotent()
    {
        var admin = new Usuario("Root", Email, "hash", Roles.Admin, "tok");
        _repo.Setup(r => r.GetByEmailAsync(Email)).ReturnsAsync(admin);

        var result = await CreateSut().SeedAsync("Root", Email, Password);

        Assert.AreEqual(AdminSeedResult.AlreadyExists, result);
        _repo.Verify(r => r.AddAsync(It.IsAny<Usuario>()), Times.Never);
    }

    [TestMethod]
    public async Task Seed_WithWeakPassword_ShouldFail()
    {
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => CreateSut().SeedAsync("Root", Email, "12345678"));

        _repo.Verify(r => r.AddAsync(It.IsAny<Usuario>()), Times.Never);
    }
}
