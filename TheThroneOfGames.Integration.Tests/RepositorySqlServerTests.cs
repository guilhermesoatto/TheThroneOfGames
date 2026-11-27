using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Infrastructure.Persistence;
using Xunit;

namespace TheThroneOfGames.Integration.Tests;

/// <summary>
/// Round-trips de persistência contra SQL Server real — pega o que o provider InMemory
/// não pega: dialeto SQL, precisão de coluna decimal, tradução de query.
/// </summary>
[Collection(SqlServerCollection.Name)]
public sealed class RepositorySqlServerTests(SqlServerFixture fixture)
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private static Jogo NovoJogo(decimal preco = 199.99m) => Jogo.Cadastrar(
        new DadosDoJogo($"Jogo {Guid.NewGuid():N}", "RPG", "Estúdio Aurora", "Descrição", preco), Agora).Value;

    [Fact]
    public async Task Jogo_persiste_preco_com_precisao_exata()
    {
        var jogo = NovoJogo(199.99m);
        await using (var write = fixture.NewContext())
        {
            await new JogoRepository(write).AdicionarAsync(jogo);
        }

        await using var read = fixture.NewContext();
        var repository = new JogoRepository(read);
        var persisted = await repository.ObterPorIdAsync(jogo.Id);

        Assert.Equal(199.99m, persisted!.Preco.Valor); // precisão exata só é garantida em banco relacional
        Assert.True(persisted.Disponivel);
        Assert.True(await repository.ExisteOutroComNomeAsync(jogo.Nome.ToUpperInvariant(), Guid.NewGuid()));
        Assert.Single(await repository.ObterPorIdsAsync([jogo.Id, Guid.NewGuid()]));
    }

    [Fact]
    public async Task Jogo_atualizado_e_indisponibilizado_persiste_as_mudancas()
    {
        var jogo = NovoJogo(99.90m);
        await using (var write = fixture.NewContext())
        {
            var repository = new JogoRepository(write);
            await repository.AdicionarAsync(jogo);
            jogo.Atualizar(new DadosDoJogo(jogo.Nome, "Ação", null, null, 49.90m), Agora);
            jogo.Indisponibilizar(Agora);
            await repository.AtualizarAsync(jogo);
        }

        await using var read = fixture.NewContext();
        var persisted = await new JogoRepository(read).ObterPorIdAsync(jogo.Id);

        Assert.Equal(49.90m, persisted!.Preco.Valor);
        Assert.Null(persisted.Fornecedor);
        Assert.False(persisted.Disponivel);
    }

    [Fact]
    public async Task Promocao_persiste_listas_em_json_e_a_consulta_de_vigentes_traduz_para_sql()
    {
        var escolhido = Guid.NewGuid();
        var promocao = Promocao.Criar(new DadosDaPromocao("Semana", null, 25, Agora, Agora.AddDays(3),
            ["RPG"], ["Estúdio Aurora"], [escolhido]), Agora).Value;
        await using (var write = fixture.NewContext())
        {
            await new PromocaoRepository(write).AdicionarAsync(promocao);
        }

        await using (var change = fixture.NewContext())
        {
            var repository = new PromocaoRepository(change);
            var loaded = await repository.ObterPorIdAsync(promocao.Id);
            // trocar a lista precisa ser detectado pelo EF
            loaded!.Alterar(new DadosDaPromocao("Semana", null, 25, Agora, Agora.AddDays(3),
                ["Corrida", "RPG"], null, [escolhido]), Agora);
            await repository.AtualizarAsync(loaded);
        }

        await using var read = fixture.NewContext();
        var readRepository = new PromocaoRepository(read);
        var persisted = await readRepository.ObterPorIdAsync(promocao.Id);

        Assert.Equal(["Corrida", "RPG"], persisted!.Alvo.Categorias);
        Assert.Empty(persisted.Alvo.Fornecedores);
        Assert.Equal([escolhido], persisted.Alvo.JogoIds);
        Assert.Contains(await readRepository.ListarVigentesAsync(Agora), p => p.Id == promocao.Id);
        Assert.DoesNotContain(await readRepository.ListarVigentesAsync(Agora.AddDays(3)), p => p.Id == promocao.Id);
    }

    [Fact]
    public async Task Usuario_persiste_e_e_encontrado_por_email_e_token()
    {
        var email = Email.Criar($"geralt-{Guid.NewGuid():N}@fcg.test").Value;
        var token = Guid.NewGuid().ToString();
        var usuario = Usuario.PreCadastrar("Geralt de Rivia", email, "hash", token, Agora).Value;
        await using (var write = fixture.NewContext())
        {
            await new UsuarioRepository(write).AdicionarAsync(usuario);
        }

        await using var read = fixture.NewContext();
        var repository = new UsuarioRepository(read);
        var byEmail = await repository.ObterPorEmailAsync(email);
        var byToken = await repository.ObterPorTokenDeAtivacaoAsync(token);

        Assert.Equal(usuario.Id, byEmail!.Id);
        Assert.Equal(PerfilDeAcesso.Usuario, byEmail.Perfil);
        Assert.Equal(SituacaoDaConta.Pendente, byEmail.Situacao);
        Assert.Equal(usuario.Id, byToken!.Id);
    }
}
