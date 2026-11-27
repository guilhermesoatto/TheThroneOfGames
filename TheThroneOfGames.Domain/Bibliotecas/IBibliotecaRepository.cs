namespace TheThroneOfGames.Domain.Bibliotecas;

public interface IBibliotecaRepository
{
    /// <summary>A biblioteca do usuário, vazia se ele ainda não adquiriu nada.</summary>
    Task<Biblioteca> ObterAsync(Guid usuarioId, CancellationToken ct = default);

    /// <summary>Grava os itens adquiridos desde a carga.</summary>
    Task SalvarAsync(Biblioteca biblioteca, CancellationToken ct = default);
}
