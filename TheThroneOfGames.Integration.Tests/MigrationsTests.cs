using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Infrastructure.Persistence;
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
    public async Task Migrations_produzem_o_mesmo_esquema_que_o_modelo()
    {
        // A migration DomainModel foi escrita à mão: o esquema dela precisa ser igual ao que o
        // EF criaria direto do modelo.
        var fromModel = new SqlServerFixture { ApplyMigrations = false };
        await fromModel.InitializeAsync();
        try
        {
            await using var modelContext = fromModel.NewContext();
            await modelContext.Database.EnsureCreatedAsync();
            await using var migratedContext = fixture.NewContext();

            var expected = await DescribeSchemaAsync(modelContext);
            var actual = await DescribeSchemaAsync(migratedContext);

            Assert.NotEmpty(expected);
            Assert.Equal(expected, actual);
        }
        finally
        {
            await fromModel.DisposeAsync();
        }
    }

    [Fact]
    public async Task Upgrade_from_phase2_schema_keeps_users_and_invalidates_used_tokens()
    {
        // Banco próprio: o teste volta o esquema ao da Fase 2, insere dados e migra de novo.
        await WithIsolatedDatabaseAsync(async (ctx, migrator) =>
        {
            await migrator.MigrateAsync("20260108050027_AddLegacyEntities");

            await ctx.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO [Usuario] ([Id], [Name], [Email], [PasswordHash], [Role], [IsActive], [ActiveToken])
                VALUES (NEWID(), 'Ativo', 'ativo@fcg.test', 'hash', 'User', 1, 'token-ja-usado'),
                       (NEWID(), 'Pendente', 'pendente@fcg.test', 'hash', 'Admin', 0, 'token-pendente');
                """);

            await migrator.MigrateAsync();

            var users = await ctx.Usuarios.AsNoTracking().OrderBy(u => u.Nome).ToListAsync();
            Assert.Equal(2, users.Count);
            Assert.Null(users[0].TokenDeAtivacao);
            Assert.Equal("ativo@fcg.test", users[0].Email.Valor);
            Assert.Equal("token-pendente", users[1].TokenDeAtivacao);
            Assert.Equal(PerfilDeAcesso.Administrador, users[1].Perfil);
        });
    }

    [Fact]
    public async Task Upgrade_to_domain_model_keeps_games_promotions_and_libraries()
    {
        await WithIsolatedDatabaseAsync(async (ctx, migrator) =>
        {
            // Último esquema antes do modelo de domínio, com dados que a API antiga aceitava.
            await migrator.MigrateAsync("RestrictGameDeletion");
            await ctx.Database.ExecuteSqlRawAsync(
                """
                DECLARE @user uniqueidentifier = NEWID(), @game uniqueidentifier = '11111111-1111-1111-1111-111111111111';
                INSERT INTO [Usuario] ([Id], [Name], [Email], [PasswordHash], [Role], [IsActive], [ActiveToken])
                VALUES (@user, 'Maria', 'maria@fcg.test', 'hash', 'User', 1, NULL);

                INSERT INTO [GameEntity] ([Id], [Name], [Genre], [Price], [Description], [IsAvailable], [CreatedAt], [UpdatedAt])
                VALUES (@game, 'Elden Ring', 'RPG', 199.90, 'Mundo aberto', 1, '2026-01-01', NULL),
                       (NEWID(), 'Elden Ring', 'RPG', 10.00, NULL, 1, '2026-02-01', NULL),
                       (NEWID(), 'Preco Negativo', 'RPG', -0.40, NULL, 1, '2026-03-01', NULL);

                INSERT INTO [Promotion] ([Id], [Discount], [ValidUntil], [Title], [Description], [GameIds])
                VALUES (NEWID(), 0.15, '2030-01-01', 'Valida', 'ok', '["11111111-1111-1111-1111-111111111111"]'),
                       (NEWID(), 1.40, '2030-01-01', 'Invalida', '', '[]'),
                       (NEWID(), 0.10, '0001-01-01', '', '', '[]');

                INSERT INTO [Purchase] ([Id], [UserId], [GameId], [PurchaseDate], [TotalPrice], [Status])
                VALUES (NEWID(), @user, @game, '2026-04-01', 150.00, 'Pending');
                """);

            await migrator.MigrateAsync();

            var games = await ctx.Jogos.AsNoTracking().OrderBy(j => j.CriadoEm).ToListAsync();
            Assert.Equal(3, games.Count);
            Assert.Equal("Elden Ring", games[0].Nome);
            Assert.Equal(199.90m, games[0].Preco.Valor);
            Assert.StartsWith("Elden Ring (repetido ", games[1].Nome);
            Assert.Equal(0m, games[2].Preco.Valor);
            Assert.False(games[2].Disponivel);

            var promotions = await ctx.Promocoes.AsNoTracking().ToListAsync();
            var valid = promotions.Single(p => p.Titulo == "Valida");
            Assert.Equal(15, valid.Desconto.Percentual);
            Assert.Null(valid.EncerradaEm);
            Assert.Equal([games[0].Id], valid.Alvo.JogoIds);
            Assert.True(valid.EstaVigente(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero)));
            var invalid = promotions.Single(p => p.Titulo == "Invalida");
            Assert.Equal(90, invalid.Desconto.Percentual);
            Assert.NotNull(invalid.EncerradaEm);
            Assert.Contains(promotions, p => p.Titulo == "Promoção sem título");

            var item = await ctx.ItensDaBiblioteca.AsNoTracking().SingleAsync();
            Assert.Equal(150.00m, item.PrecoPago.Valor);
            Assert.Equal(games[0].Id, item.JogoId);
        });
    }

    private static async Task WithIsolatedDatabaseAsync(Func<MainDbContext, IMigrator, Task> test)
    {
        var isolated = new SqlServerFixture();
        await isolated.InitializeAsync();
        try
        {
            await using var ctx = isolated.NewContext();
            await test(ctx, ctx.GetService<IMigrator>());
        }
        finally
        {
            await isolated.DisposeAsync();
        }
    }

    /// <summary>Colunas, índices e chaves estrangeiras, em texto, sem nomes de defaults.</summary>
    private static async Task<List<string>> DescribeSchemaAsync(MainDbContext ctx)
    {
        const string sql = """
            SELECT CONCAT('coluna ', t.name, '.', c.name, ' ', ty.name, ' ', c.max_length, ' ', c.precision, ',', c.scale,
                          ' nulo=', c.is_nullable) AS [Value]
            FROM sys.columns c
            JOIN sys.tables t ON t.object_id = c.object_id
            JOIN sys.types ty ON ty.user_type_id = c.user_type_id
            WHERE t.name <> '__EFMigrationsHistory'
            UNION ALL
            SELECT CONCAT('indice ', t.name, '.', i.name, ' unico=', i.is_unique, ' pk=', i.is_primary_key, ' (',
                          STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY ic.key_ordinal), ')')
            FROM sys.indexes i
            JOIN sys.tables t ON t.object_id = i.object_id
            JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE t.name <> '__EFMigrationsHistory' AND i.name IS NOT NULL
            GROUP BY t.name, i.name, i.is_unique, i.is_primary_key
            UNION ALL
            SELECT CONCAT('fk ', name, ' ', OBJECT_NAME(parent_object_id), '->', OBJECT_NAME(referenced_object_id),
                          ' ', delete_referential_action_desc COLLATE DATABASE_DEFAULT)
            FROM sys.foreign_keys
            """;

        var lines = await ctx.Database.SqlQueryRaw<string>(sql).ToListAsync();
        return lines.Order(StringComparer.Ordinal).ToList();
    }
}
