using TheThroneOfGames.Application.Abstractions;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Application.Catalogo;

/// <summary>Casos de uso do catálogo de jogos.</summary>
public class JogoService(IJogoRepository jogos, IPublicadorDeEventos eventos, TimeProvider relogio)
{
    /// <summary>Visão do Administrador: inclui os indisponíveis.</summary>
    public Task<IReadOnlyList<Jogo>> ListarAsync(CancellationToken ct = default) => jogos.ListarAsync(ct);

    /// <summary>Visão do usuário: somente jogos disponíveis.</summary>
    public Task<IReadOnlyList<Jogo>> ListarCatalogoAsync(CancellationToken ct = default) =>
        jogos.ListarDisponiveisAsync(ct);

    public async Task<Result<Jogo>> ObterAsync(Guid id, CancellationToken ct = default) =>
        await jogos.ObterPorIdAsync(id, ct) is { } jogo ? jogo : Jogo.NaoEncontrado;

    public async Task<Result<Jogo>> CadastrarAsync(DadosDoJogo dados, CancellationToken ct = default)
    {
        var criado = Jogo.Cadastrar(dados, Agora);
        if (criado.IsFailure) return criado.Error;

        if (await jogos.ExisteOutroComNomeAsync(criado.Value.Nome, criado.Value.Id, ct)) return Jogo.NomeEmUso;

        await jogos.AdicionarAsync(criado.Value, ct);
        await eventos.PublicarEventosDeAsync(criado.Value, ct);
        return criado.Value;
    }

    public async Task<Result<Jogo>> AtualizarAsync(Guid id, DadosDoJogo dados, CancellationToken ct = default)
    {
        var jogo = await jogos.ObterPorIdAsync(id, ct);
        if (jogo is null) return Jogo.NaoEncontrado;

        // A checagem vem antes de alterar a entidade, para nada mudar se o nome estiver em uso.
        if (await jogos.ExisteOutroComNomeAsync(Texto.Aparar(dados.Nome), id, ct)) return Jogo.NomeEmUso;

        var atualizado = jogo.Atualizar(dados, Agora);
        if (atualizado.IsFailure) return atualizado.Error;

        await GravarAsync(jogo, ct);
        return jogo;
    }

    /// <summary>O "excluir" do Administrador (R5).</summary>
    public Task<Result<Unit>> IndisponibilizarAsync(Guid id, CancellationToken ct = default) =>
        MudarAsync(id, jogo => jogo.Indisponibilizar(Agora), ct);

    /// <summary>Única forma de um jogo indisponível voltar (R17).</summary>
    public Task<Result<Unit>> DisponibilizarAsync(Guid id, CancellationToken ct = default) =>
        MudarAsync(id, jogo => jogo.Disponibilizar(Agora), ct);

    private DateTimeOffset Agora => relogio.GetUtcNow();

    private async Task<Result<Unit>> MudarAsync(Guid id, Action<Jogo> mudanca, CancellationToken ct)
    {
        var jogo = await jogos.ObterPorIdAsync(id, ct);
        if (jogo is null) return Jogo.NaoEncontrado;

        mudanca(jogo);
        await GravarAsync(jogo, ct);
        return Result.Ok();
    }

    private async Task GravarAsync(Jogo jogo, CancellationToken ct)
    {
        await jogos.AtualizarAsync(jogo, ct);
        await eventos.PublicarEventosDeAsync(jogo, ct);
    }
}
