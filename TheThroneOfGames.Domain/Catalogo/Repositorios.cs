namespace TheThroneOfGames.Domain.Catalogo;

public interface IJogoRepository
{
    Task<Jogo?> ObterPorIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Jogo>> ObterPorIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>Há outro jogo com este nome, sem diferenciar maiúsculas (R8)?</summary>
    Task<bool> ExisteOutroComNomeAsync(string nome, Guid ignorarId, CancellationToken ct = default);

    Task<IReadOnlyList<Jogo>> ListarAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Jogo>> ListarDisponiveisAsync(CancellationToken ct = default);
    Task AdicionarAsync(Jogo jogo, CancellationToken ct = default);
    Task AtualizarAsync(Jogo jogo, CancellationToken ct = default);
}

public interface IPromocaoRepository
{
    Task<Promocao?> ObterPorIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Promocao>> ListarAsync(CancellationToken ct = default);

    /// <summary>Promoções não encerradas cuja vigência contém o instante.</summary>
    Task<IReadOnlyList<Promocao>> ListarVigentesAsync(DateTimeOffset instante, CancellationToken ct = default);

    Task AdicionarAsync(Promocao promocao, CancellationToken ct = default);
    Task AtualizarAsync(Promocao promocao, CancellationToken ct = default);
}
