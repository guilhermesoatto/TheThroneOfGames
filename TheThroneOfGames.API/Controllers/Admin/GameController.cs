using Microsoft.AspNetCore.Mvc;
using TheThroneOfGames.API.Controllers.Base;
using TheThroneOfGames.API.Http;
using TheThroneOfGames.API.Models.DTO;
using TheThroneOfGames.API.Swagger;
using TheThroneOfGames.Application.Catalogo;

namespace TheThroneOfGames.API.Controllers.Admin;

[Route("api/admin/game")]
[Tags(Secoes.AdminJogos)]
public class GameController(JogoService jogos) : AdminControllerBase
{
    /// <summary>Lista todos os jogos, inclusive os que saíram do catálogo.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<GameResponse>), 200)]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        Ok((await jogos.ListarAsync(ct)).Select(GameResponse.De));

    /// <summary>Consulta um jogo.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GameResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
        (await jogos.ObterAsync(id, ct)).Match<IActionResult>(jogo => Ok(GameResponse.De(jogo)), this.Erro);

    /// <summary>Cadastra um jogo. O nome é único.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(GameResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Create([FromBody] GameRequest request, CancellationToken ct) =>
        (await jogos.CadastrarAsync(request.ParaDados(), ct)).Match<IActionResult>(
            jogo => CreatedAtAction(nameof(GetById), new { id = jogo.Id }, GameResponse.De(jogo)),
            this.Erro);

    /// <summary>Altera os dados de um jogo, sem mudar a disponibilidade.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(GameResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Update(Guid id, [FromBody] GameRequest request, CancellationToken ct) =>
        (await jogos.AtualizarAsync(id, request.ParaDados(), ct)).Match<IActionResult>(
            jogo => Ok(GameResponse.De(jogo)), this.Erro);

    /// <summary>Exclui o jogo do catálogo. Nada é apagado, e quem o adquiriu continua com ele.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        (await jogos.IndisponibilizarAsync(id, ct)).Match<IActionResult>(_ => NoContent(), this.Erro);

    /// <summary>Devolve ao catálogo um jogo excluído.</summary>
    [HttpPost("{id:guid}/enable")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Enable(Guid id, CancellationToken ct) =>
        (await jogos.DisponibilizarAsync(id, ct)).Match<IActionResult>(_ => NoContent(), this.Erro);
}
