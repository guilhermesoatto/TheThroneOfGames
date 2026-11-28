using System.ComponentModel.DataAnnotations;
using TheThroneOfGames.Application.Catalogo;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.API.Models.DTO;

// O preço e o desconto são obrigatórios: sem isso, a omissão viraria zero.
// A disponibilidade não faz parte do pedido: muda só por DELETE e por POST .../enable (R17).

public record GameRequest(
    string? Name,
    string? Genre,
    [Required] decimal? Price,
    string? Supplier = null,
    string? Description = null)
{
    public DadosDoJogo ParaDados() => new(Name, Genre, Supplier, Description, Price!.Value);
}

public record GameResponse(
    Guid Id,
    string Name,
    string Genre,
    string? Supplier,
    string? Description,
    decimal Price,
    bool IsAvailable,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static GameResponse De(Jogo jogo) => new(
        jogo.Id, jogo.Nome, jogo.Genero, jogo.Fornecedor, jogo.Descricao, jogo.Preco.Valor, jogo.Disponivel,
        jogo.CriadoEm, jogo.AtualizadoEm);
}

/// <summary>Uma página de resultados.</summary>
public record PageResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems, int TotalPages)
{
    public static PageResponse<T> De<TOrigem>(Pagina<TOrigem> pagina, Func<TOrigem, T> conversao) => new(
        pagina.Itens.Select(conversao).ToList(), pagina.Paginacao.Numero, pagina.Paginacao.Tamanho,
        pagina.TotalDeItens, pagina.TotalDePaginas);
}

/// <summary>Jogo como o usuário o vê: preço de lista e preço vigente.</summary>
public record CatalogGameResponse(
    Guid Id,
    string Name,
    string Genre,
    string? Supplier,
    string? Description,
    decimal Price,
    decimal CurrentPrice,
    int? DiscountPercent,
    Guid? PromotionId)
{
    public static CatalogGameResponse De(JogoComPreco item) => new(
        item.Jogo.Id, item.Jogo.Nome, item.Jogo.Genero, item.Jogo.Fornecedor, item.Jogo.Descricao,
        item.Jogo.Preco.Valor, item.Cotacao.Preco.Valor, item.Cotacao.DescontoPercentual, item.Cotacao.PromocaoId);
}

/// <summary>O alvo é a união de categorias (gêneros), fornecedores e jogos escolhidos.</summary>
public record PromotionRequest(
    string? Title,
    string? Description,
    [Required] int? DiscountPercent,
    [Required] DateTimeOffset? StartsAt,
    [Required] DateTimeOffset? EndsAt,
    string[]? Categories = null,
    string[]? Suppliers = null,
    Guid[]? GameIds = null)
{
    public DadosDaPromocao ParaDados() => new(Title, Description, DiscountPercent!.Value, StartsAt!.Value,
        EndsAt!.Value, Categories, Suppliers, GameIds);
}

public record PromotionResponse(
    Guid Id,
    string Title,
    string? Description,
    int DiscountPercent,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    DateTimeOffset? EndedAt,
    bool IsActive,
    IReadOnlyList<string> Categories,
    IReadOnlyList<string> Suppliers,
    IReadOnlyList<Guid> GameIds)
{
    public static PromotionResponse De(Promocao promocao, DateTimeOffset agora) => new(
        promocao.Id, promocao.Titulo, promocao.Descricao, promocao.Desconto.Percentual, promocao.InicioEm,
        promocao.FimEm, promocao.EncerradaEm, promocao.EstaVigente(agora), promocao.Alvo.Categorias,
        promocao.Alvo.Fornecedores, promocao.Alvo.JogoIds);
}
