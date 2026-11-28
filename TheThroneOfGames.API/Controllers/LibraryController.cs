using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheThroneOfGames.API.Http;
using TheThroneOfGames.API.Models.DTO;
using TheThroneOfGames.API.Swagger;
using TheThroneOfGames.Application.Bibliotecas;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.API.Controllers;

/// <summary>Biblioteca de jogos de quem está autenticado.</summary>
[ApiController]
[Route("api/library")]
[Tags(Secoes.Biblioteca)]
[Authorize]
public class LibraryController(BibliotecaService biblioteca) : ControllerBase
{
    /// <summary>Meus jogos, inclusive os que saíram do catálogo.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<LibraryItemResponse>), 200)]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        if (User.UsuarioId() is not { } usuarioId) return Unauthorized();

        return Ok((await biblioteca.ListarAsync(usuarioId, ct)).Select(LibraryItemResponse.De));
    }

    /// <summary>Jogos que ainda posso adquirir, com o preço vigente.</summary>
    [HttpGet("available")]
    [ProducesResponseType(typeof(PageResponse<CatalogGameResponse>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    public async Task<IActionResult> GetAvailable(
        [FromQuery] string? search = null,
        [FromQuery] string? genre = null,
        [FromQuery] string? supplier = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Paginacao.TamanhoPadrao,
        CancellationToken ct = default)
    {
        if (User.UsuarioId() is not { } usuarioId) return Unauthorized();

        return (await biblioteca.ListarDisponiveisAsync(usuarioId, new FiltroDoCatalogo(search, genre, supplier),
                page, pageSize, ct))
            .Match<IActionResult>(
                pagina => Ok(PageResponse<CatalogGameResponse>.De(pagina, CatalogGameResponse.De)),
                this.Erro);
    }

    /// <summary>Adquire um jogo pelo preço vigente. Não há pagamento nesta fase.</summary>
    [HttpPost("{gameId:guid}")]
    [ProducesResponseType(typeof(LibraryItemResponse), 201)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Acquire(Guid gameId, CancellationToken ct)
    {
        if (User.UsuarioId() is not { } usuarioId) return Unauthorized();

        return (await biblioteca.AdquirirAsync(usuarioId, gameId, ct)).Match<IActionResult>(
            item => CreatedAtAction(nameof(GetMine), LibraryItemResponse.De(item)),
            this.Erro);
    }
}
