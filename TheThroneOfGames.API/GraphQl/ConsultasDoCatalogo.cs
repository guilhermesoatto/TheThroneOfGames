using HotChocolate;
using TheThroneOfGames.API.Models.DTO;
using TheThroneOfGames.Application.Catalogo;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.API.GraphQl;

/// <summary>Uma página do catálogo no GraphQL.</summary>
public sealed record GamePage(
    IReadOnlyList<CatalogGameResponse> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages);

/// <summary>
/// Somente leitura: usa o mesmo caso de uso da rota REST, então o preço vigente e os limites de
/// página são os mesmos. Não há mutações.
/// </summary>
[GraphQLName("Query")]
public sealed class ConsultasDoCatalogo
{
    [GraphQLDescription("Jogos disponíveis, com o preço vigente. Os filtros podem ser combinados.")]
    public async Task<GamePage> GetGamesAsync(
        [Service] CatalogoService catalogo,
        [GraphQLDescription("Parte do nome do jogo.")] string? search = null,
        [GraphQLDescription("Gênero (categoria).")] string? genre = null,
        [GraphQLDescription("Fornecedor.")] string? supplier = null,
        [GraphQLDescription("Número da página, a partir de 1.")] int page = 1,
        [GraphQLDescription("Itens por página, de 1 a 100.")] int pageSize = Paginacao.TamanhoPadrao,
        CancellationToken ct = default)
    {
        var resultado = await catalogo.ConsultarAsync(new FiltroDoCatalogo(search, genre, supplier), page, pageSize,
            ct);

        return resultado.Match(
            pagina => new GamePage(pagina.Itens.Select(CatalogGameResponse.De).ToList(), pagina.Paginacao.Numero,
                pagina.Paginacao.Tamanho, pagina.TotalDeItens, pagina.TotalDePaginas),
            erro => throw new GraphQLException(
                ErrorBuilder.New().SetMessage(erro.Message).SetCode(erro.Code).Build()));
    }
}
