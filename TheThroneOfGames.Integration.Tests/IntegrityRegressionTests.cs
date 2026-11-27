using TheThroneOfGames.Domain.Entities;
using TheThroneOfGames.Domain.Exceptions;
using TheThroneOfGames.Infrastructure.Repository;
using Xunit;

namespace TheThroneOfGames.Integration.Tests;

/// <summary>
/// Integridade garantida pelo banco, que o provider InMemory não valida
/// (falhas F3 e F4 de docs/fase-1/PLANO-FASE-1.md).
/// </summary>
[Collection(SqlServerCollection.Name)]
public sealed class IntegrityRegressionTests(SqlServerFixture fixture)
{
    private static Usuario NewUsuario(string email) =>
        new("Jogador", email, "hash", Roles.User, Guid.NewGuid().ToString());

    [Fact]
    public async Task F4_banco_nao_apaga_a_biblioteca_junto_com_o_jogo()
    {
        var (game, purchase) = await SeedPurchasedGameAsync();

        await using (var delete = fixture.NewContext())
        {
            await Assert.ThrowsAnyAsync<Exception>(
                () => new BaseRepository<GameEntity>(delete).DeleteAsync(game.Id));
        }

        await using var read = fixture.NewContext();
        Assert.NotNull(await read.Set<PurchaseEntity>().FindAsync(purchase.Id));
    }

    private async Task<(GameEntity Game, PurchaseEntity Purchase)> SeedPurchasedGameAsync()
    {
        var user = NewUsuario($"dono-{Guid.NewGuid():N}@fcg.test");
        var game = new GameEntity { Id = Guid.NewGuid(), Name = $"Jogo {Guid.NewGuid():N}", Genre = "RPG", Price = 10m };
        var purchase = new PurchaseEntity
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            GameId = game.Id,
            TotalPrice = game.Price,
            PurchaseDate = DateTime.UtcNow
        };

        await using var write = fixture.NewContext();
        write.AddRange(user, game, purchase);
        await write.SaveChangesAsync();
        return (game, purchase);
    }

    [Fact]
    public async Task F3_banco_recusa_dois_usuarios_com_o_mesmo_email()
    {
        var email = $"duplicado-{Guid.NewGuid():N}@fcg.test";
        await using (var first = fixture.NewContext())
        {
            await new UsuarioRepository(first).AddAsync(NewUsuario(email));
        }

        await using var second = fixture.NewContext();

        await Assert.ThrowsAsync<ConflictException>(
            () => new UsuarioRepository(second).AddAsync(NewUsuario(email)));
    }
}
