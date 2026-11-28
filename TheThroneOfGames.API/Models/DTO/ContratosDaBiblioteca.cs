using TheThroneOfGames.Application.Bibliotecas;

namespace TheThroneOfGames.API.Models.DTO;

/// <summary>Um jogo da biblioteca, com o preço pago na aquisição.</summary>
public record LibraryItemResponse(
    Guid GameId,
    string Name,
    string Genre,
    string? Supplier,
    decimal PricePaid,
    Guid? PromotionId,
    DateTime AcquiredAt,
    bool IsAvailable)
{
    public static LibraryItemResponse De(ItemComJogo item) => new(
        item.Jogo.Id, item.Jogo.Nome, item.Jogo.Genero, item.Jogo.Fornecedor, item.Item.PrecoPago.Valor,
        item.Item.PromocaoId, EmUtc(item.Item.AdquiridoEm), item.Jogo.Disponivel);

    public static LibraryItemResponse De(ItemDaBibliotecaLido item) => new(
        item.JogoId, item.Nome, item.Genero, item.Fornecedor, item.PrecoPago, item.PromocaoId,
        EmUtc(item.AdquiridoEm), item.Disponivel);

    // O banco não guarda o fuso: as datas são gravadas em UTC.
    private static DateTime EmUtc(DateTime data) => DateTime.SpecifyKind(data, DateTimeKind.Utc);
}
