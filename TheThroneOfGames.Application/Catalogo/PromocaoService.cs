using TheThroneOfGames.Application.Abstractions;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Application.Catalogo;

/// <summary>Casos de uso das promoções.</summary>
public class PromocaoService(
    IPromocaoRepository promocoes,
    IJogoRepository jogos,
    IPublicadorDeEventos eventos,
    TimeProvider relogio)
{
    private static readonly ValidationError JogoInexistente =
        new("promocao.jogo_inexistente", "A lista de jogos da promoção tem um jogo que não existe.");

    public Task<IReadOnlyList<Promocao>> ListarAsync(CancellationToken ct = default) => promocoes.ListarAsync(ct);

    public async Task<Result<Promocao>> ObterAsync(Guid id, CancellationToken ct = default) =>
        await promocoes.ObterPorIdAsync(id, ct) is { } promocao ? promocao : Promocao.NaoEncontrada;

    public async Task<Result<Promocao>> CriarAsync(DadosDaPromocao dados, CancellationToken ct = default)
    {
        var criada = Promocao.Criar(dados, Agora);
        if (criada.IsFailure) return criada.Error;

        if (!await JogosExistemAsync(criada.Value.JogoIds, ct)) return JogoInexistente;

        await promocoes.AdicionarAsync(criada.Value, ct);
        await eventos.PublicarEventosDeAsync(criada.Value, ct);
        return criada.Value;
    }

    public async Task<Result<Promocao>> AlterarAsync(Guid id, DadosDaPromocao dados, CancellationToken ct = default)
    {
        var promocao = await promocoes.ObterPorIdAsync(id, ct);
        if (promocao is null) return Promocao.NaoEncontrada;

        var alvo = (dados.JogoIds ?? []).Where(jogoId => jogoId != Guid.Empty).Distinct().ToList();
        if (!await JogosExistemAsync(alvo, ct)) return JogoInexistente;

        var alterada = promocao.Alterar(dados, Agora);
        if (alterada.IsFailure) return alterada.Error;

        await GravarAsync(promocao, ct);
        return promocao;
    }

    /// <summary>O "excluir" do Administrador: encerra sem apagar (R16).</summary>
    public async Task<Result<Unit>> EncerrarAsync(Guid id, CancellationToken ct = default)
    {
        var promocao = await promocoes.ObterPorIdAsync(id, ct);
        if (promocao is null) return Promocao.NaoEncontrada;

        var encerrada = promocao.Encerrar(Agora);
        if (encerrada.IsFailure) return encerrada;

        await GravarAsync(promocao, ct);
        return encerrada;
    }

    private DateTimeOffset Agora => relogio.GetUtcNow();

    private async Task<bool> JogosExistemAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        ids.Count == 0 || (await jogos.ObterPorIdsAsync(ids, ct)).Count == ids.Count;

    private async Task GravarAsync(Promocao promocao, CancellationToken ct)
    {
        await promocoes.AtualizarAsync(promocao, ct);
        await eventos.PublicarEventosDeAsync(promocao, ct);
    }
}
