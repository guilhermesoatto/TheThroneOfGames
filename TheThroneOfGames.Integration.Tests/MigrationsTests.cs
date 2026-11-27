using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace TheThroneOfGames.Integration.Tests;

[Collection(SqlServerCollection.Name)]
public sealed class MigrationsTests(SqlServerFixture fixture)
{
    [Fact]
    public async Task Database_is_reachable()
    {
        await using var ctx = fixture.NewContext();
        Assert.True(await ctx.Database.CanConnectAsync());
    }

    [Fact]
    public async Task All_migrations_are_applied_with_none_pending()
    {
        await using var ctx = fixture.NewContext();

        var pending = await ctx.Database.GetPendingMigrationsAsync();
        Assert.Empty(pending);

        var applied = (await ctx.Database.GetAppliedMigrationsAsync()).ToList();
        var defined = ctx.Database.GetMigrations().ToList();
        Assert.Equal(defined, applied);
    }

    [Fact]
    public async Task Upgrade_from_phase2_schema_keeps_users_and_invalidates_used_tokens()
    {
        // Banco próprio: o teste volta o esquema ao da Fase 2, insere dados e migra de novo.
        var isolated = new SqlServerFixture();
        await isolated.InitializeAsync();
        try
        {
            await using var ctx = isolated.NewContext();
            var migrator = ctx.GetService<IMigrator>();
            await migrator.MigrateAsync("20260108050027_AddLegacyEntities");

            await ctx.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO [Usuario] ([Id], [Name], [Email], [PasswordHash], [Role], [IsActive], [ActiveToken])
                VALUES (NEWID(), 'Ativo', 'ativo@fcg.test', 'hash', 'User', 1, 'token-ja-usado'),
                       (NEWID(), 'Pendente', 'pendente@fcg.test', 'hash', 'User', 0, 'token-pendente');
                """);

            await migrator.MigrateAsync();

            var users = await ctx.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync();
            Assert.Equal(2, users.Count);
            Assert.Null(users[0].ActiveToken);
            Assert.Equal("token-pendente", users[1].ActiveToken);
        }
        finally
        {
            await isolated.DisposeAsync();
        }
    }
}
