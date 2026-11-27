using Microsoft.AspNetCore.Mvc;
using TheThroneOfGames.API.Controllers.Base;
using TheThroneOfGames.API.Http;
using TheThroneOfGames.API.Models.DTO;
using TheThroneOfGames.Application.Identidade;

namespace TheThroneOfGames.API.Controllers.Admin;

[Route("api/admin/user-management")]
public class UserManagementController(UsuarioService usuarios) : AdminControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<UserResponse>), 200)]
    public async Task<IActionResult> GetAllUsers(CancellationToken ct) =>
        Ok((await usuarios.ListarAsync(ct)).Select(UserResponse.De));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetUserById(Guid id, CancellationToken ct) =>
        (await usuarios.ObterAsync(id, ct)).Match<IActionResult>(
            usuario => Ok(UserResponse.De(usuario)), this.Erro);

    [HttpPut("{id:guid}/role")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdateUserRole(Guid id, [FromBody] UserRoleRequest request,
        CancellationToken ct) =>
        (await usuarios.AlterarPerfilDeAcessoAsync(SolicitanteId, id, request.Role, ct))
            .Match<IActionResult>(_ => Ok(), this.Erro);

    [HttpPost("{id:guid}/disable")]
    [ProducesResponseType(200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DisableUser(Guid id, CancellationToken ct) =>
        (await usuarios.DesativarAsync(SolicitanteId, id, ct)).Match<IActionResult>(_ => Ok(), this.Erro);

    [HttpPost("{id:guid}/enable")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> EnableUser(Guid id, CancellationToken ct) =>
        (await usuarios.ReativarAsync(id, ct)).Match<IActionResult>(_ => Ok(), this.Erro);
}
