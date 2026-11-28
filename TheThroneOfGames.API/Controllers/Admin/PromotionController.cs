using Microsoft.AspNetCore.Mvc;
using TheThroneOfGames.API.Controllers.Base;
using TheThroneOfGames.API.Http;
using TheThroneOfGames.API.Models.DTO;
using TheThroneOfGames.API.Swagger;
using TheThroneOfGames.Application.Catalogo;

namespace TheThroneOfGames.API.Controllers.Admin;

[Route("api/admin/promotion")]
[Tags(Secoes.AdminPromocoes)]
public class PromotionController(PromocaoService promocoes, TimeProvider relogio) : AdminControllerBase
{
    /// <summary>Lista as promoções, vigentes ou não.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<PromotionResponse>), 200)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var agora = relogio.GetUtcNow();
        return Ok((await promocoes.ListarAsync(ct)).Select(p => PromotionResponse.De(p, agora)));
    }

    /// <summary>Consulta uma promoção.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PromotionResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
        (await promocoes.ObterAsync(id, ct)).Match<IActionResult>(
            promocao => Ok(PromotionResponse.De(promocao, relogio.GetUtcNow())), this.Erro);

    /// <summary>Cria uma promoção para categorias, fornecedores, jogos escolhidos ou uma mistura deles.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PromotionResponse), 201)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> Create([FromBody] PromotionRequest request, CancellationToken ct) =>
        (await promocoes.CriarAsync(request.ParaDados(), ct)).Match<IActionResult>(
            promocao => CreatedAtAction(nameof(GetById), new { id = promocao.Id },
                PromotionResponse.De(promocao, relogio.GetUtcNow())),
            this.Erro);

    /// <summary>Altera uma promoção que ainda não foi encerrada.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(PromotionResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Update(Guid id, [FromBody] PromotionRequest request, CancellationToken ct) =>
        (await promocoes.AlterarAsync(id, request.ParaDados(), ct)).Match<IActionResult>(
            promocao => Ok(PromotionResponse.De(promocao, relogio.GetUtcNow())), this.Erro);

    /// <summary>Encerra a promoção. O registro é mantido e os preços já pagos não mudam.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        (await promocoes.EncerrarAsync(id, ct)).Match<IActionResult>(_ => NoContent(), this.Erro);
}
