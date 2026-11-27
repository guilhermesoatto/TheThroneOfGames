using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheThroneOfGames.API.Models.DTO;
using TheThroneOfGames.Application.Catalogo;

namespace TheThroneOfGames.API.Controllers;

[ApiController]
[Route("api/game")]
public class GameController(JogoService jogos) : ControllerBase
{
    /// <summary>Catálogo: jogos disponíveis, para qualquer usuário autenticado.</summary>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(List<GameResponse>), 200)]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        Ok((await jogos.ListarCatalogoAsync(ct)).Select(GameResponse.De));
}
