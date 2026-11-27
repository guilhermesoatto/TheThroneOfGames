using Microsoft.EntityFrameworkCore;
using TheThroneOfGames.Domain.Bibliotecas;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;
using TheThroneOfGames.Infrastructure.Persistence;
using Xunit;

namespace TheThroneOfGames.Integration.Tests;

/// <summary>
/// Integridade garantida pelo banco, que o provider InMemory não valida
/// (falhas F3 e F4 de docs/fase-1/PLANO-FASE-1.md e regras R4 e R11).
/// </summary>
[Collection(SqlServerCollection.Name)]
public sealed class IntegrityRegressionTests(SqlServerFixture fixture)
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private static Usuario NewUsuario(string email) =>
        Usuario.PreCadastrar("Jogador", Email.Criar(email).Value, "hash", Guid.NewGuid().ToString(), Agora).Value;

    private static CotacaoDePreco Cotacao(Jogo jogo) => PoliticaDePreco.CalcularPrecoVigente(jogo, [], Agora);

    [Fact]
    public async Task F4_banco_nao_apaga_a_biblioteca_junto_com_o_jogo()
    {
        var (usuario, jogo) = await SeedLibraryAsync();

        await using (var delete = fixture.NewContext())
        {
            delete.Remove(await delete.Jogos.SingleAsync(j => j.Id == jogo.Id));
            await Assert.ThrowsAsync<DbUpdateException>(() => delete.SaveChangesAsync());
        }

        await using var read = fixture.NewContext();
        Assert.True((await new BibliotecaRepository(read).ObterAsync(usuario.Id)).Possui(jogo.Id));
    }

    [Fact]
    public async Task R11_banco_recusa_apagar_usuario_com_biblioteca()
    {
        var (usuario, _) = await SeedLibraryAsync();

        await using var delete = fixture.NewContext();
        delete.Remove(await delete.Usuarios.SingleAsync(u => u.Id == usuario.Id));

        await Assert.ThrowsAsync<DbUpdateException>(() => delete.SaveChangesAsync());
    }

    [Fact]
    public async Task R4_banco_recusa_o_mesmo_jogo_duas_vezes_em_aquisicoes_simultaneas()
    {
        var (usuario, jogo) = await SeedLibraryAsync(acquire: false);
        await using var firstContext = fixture.NewContext();
        await using var secondContext = fixture.NewContext();
        var firstRepository = new BibliotecaRepository(firstContext);
        var secondRepository = new BibliotecaRepository(secondContext);
        // as duas requisições carregam a biblioteca antes de qualquer gravação
        var first = await firstRepository.ObterAsync(usuario.Id);
        var second = await secondRepository.ObterAsync(usuario.Id);
        first.Adquirir(jogo, Cotacao(jogo), PerfilDeAcesso.Usuario, Agora);
        second.Adquirir(jogo, Cotacao(jogo), PerfilDeAcesso.Usuario, Agora);

        await firstRepository.SalvarAsync(first);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => secondRepository.SalvarAsync(second));
    }

    [Fact]
    public async Task F3_banco_recusa_dois_usuarios_com_o_mesmo_email()
    {
        var email = $"duplicado-{Guid.NewGuid():N}@fcg.test";
        await using (var first = fixture.NewContext())
        {
            await new UsuarioRepository(first).AdicionarAsync(NewUsuario(email));
        }

        await using var second = fixture.NewContext();

        await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => new UsuarioRepository(second).AdicionarAsync(NewUsuario(email.ToUpperInvariant())));
    }

    private async Task<(Usuario Usuario, Jogo Jogo)> SeedLibraryAsync(bool acquire = true)
    {
        var usuario = NewUsuario($"dono-{Guid.NewGuid():N}@fcg.test");
        var jogo = Jogo.Cadastrar(new DadosDoJogo($"Jogo {Guid.NewGuid():N}", "RPG", null, null, 10m), Agora).Value;
        await using var write = fixture.NewContext();
        await new UsuarioRepository(write).AdicionarAsync(usuario);
        await new JogoRepository(write).AdicionarAsync(jogo);

        if (acquire)
        {
            var repository = new BibliotecaRepository(write);
            Biblioteca biblioteca = await repository.ObterAsync(usuario.Id);
            biblioteca.Adquirir(jogo, Cotacao(jogo), PerfilDeAcesso.Usuario, Agora);
            await repository.SalvarAsync(biblioteca);
        }

        return (usuario, jogo);
    }
}
