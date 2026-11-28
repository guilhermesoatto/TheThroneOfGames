using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheThroneOfGames.API.Http;
using TheThroneOfGames.API.Models.DTO;
using TheThroneOfGames.API.Swagger;
using TheThroneOfGames.Application.Catalogo;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.API.Controllers;

[ApiController]
[Route("api/game")]
[Tags(Secoes.Catalogo)]
public class GameController(CatalogoService catalogo) : ControllerBase
{
    /// <summary>Catálogo: jogos disponíveis com o preço vigente, para qualquer usuário autenticado.</summary>
    /// <param name="search">Parte do nome do jogo.</param>
    /// <param name="genre">Gênero (categoria).</param>
    /// <param name="supplier">Fornecedor.</param>
    /// <param name="page">Número da página, a partir de 1.</param>
    /// <param name="pageSize">Itens por página, de 1 a 100.</param>
    /// <param name="ct"></param>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(PageResponse<CatalogGameResponse>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    public async Task<IActionResult> Get(
        [FromQuery] string? search = null,
        [FromQuery] string? genre = null,
        [FromQuery] string? supplier = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Paginacao.TamanhoPadrao,
        CancellationToken ct = default) =>
        (await catalogo.ConsultarAsync(new FiltroDoCatalogo(search, genre, supplier), page, pageSize, ct))
            .Match<IActionResult>(
                pagina => Ok(PageResponse<CatalogGameResponse>.De(pagina, CatalogGameResponse.De)),
                this.Erro);
}
