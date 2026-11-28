namespace TheThroneOfGames.Application.Bibliotecas;

/// <summary>Um jogo da biblioteca, como a consulta o devolve.</summary>
public sealed record ItemDaBibliotecaLido(
    Guid JogoId,
    string Nome,
    string Genero,
    string? Fornecedor,
    decimal PrecoPago,
    Guid? PromocaoId,
    DateTime AdquiridoEm,
    bool Disponivel);

/// <summary>
/// Porta de leitura da biblioteca. A consulta não passa pelos agregados: não há regra a aplicar,
/// só dados a juntar.
/// </summary>
public interface IConsultaDaBiblioteca
{
    /// <summary>Os jogos do usuário, inclusive os que saíram do catálogo, na ordem de aquisição.</summary>
    Task<IReadOnlyList<ItemDaBibliotecaLido>> ListarAsync(Guid usuarioId, CancellationToken ct = default);
}
