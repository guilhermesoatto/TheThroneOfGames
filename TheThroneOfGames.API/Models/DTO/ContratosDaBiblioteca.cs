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
        item.Item.PromocaoId, DateTime.SpecifyKind(item.Item.AdquiridoEm, DateTimeKind.Utc), item.Jogo.Disponivel);
}
