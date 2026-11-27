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
