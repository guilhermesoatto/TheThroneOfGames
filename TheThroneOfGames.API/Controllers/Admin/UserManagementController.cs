using Microsoft.AspNetCore.Mvc;
using TheThroneOfGames.API.Controllers.Base;
using TheThroneOfGames.API.Http;
using TheThroneOfGames.API.Models.DTO;
using TheThroneOfGames.API.Swagger;
using TheThroneOfGames.Application.Identidade;

namespace TheThroneOfGames.API.Controllers.Admin;

[Route("api/admin/user-management")]
[Tags(Secoes.AdminUsuarios)]
public class UserManagementController(UsuarioService usuarios) : AdminControllerBase
{
    /// <summary>Lista os usuários.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<UserResponse>), 200)]
    public async Task<IActionResult> GetAllUsers(CancellationToken ct) =>
        Ok((await usuarios.ListarAsync(ct)).Select(UserResponse.De));

    /// <summary>Consulta um usuário.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetUserById(Guid id, CancellationToken ct) =>
        (await usuarios.ObterAsync(id, ct)).Match<IActionResult>(
            usuario => Ok(UserResponse.De(usuario)), this.Erro);

    /// <summary>Cadastra um usuário já ativo, com o perfil escolhido.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(UserResponse), 201)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> CreateUser([FromBody] AdminCreateUserRequest request, CancellationToken ct) =>
        (await usuarios.CadastrarPorAdminAsync(request.Name, request.Email, request.Password, request.Role, ct))
            .Match<IActionResult>(
                usuario => CreatedAtAction(nameof(GetUserById), new { id = usuario.Id }, UserResponse.De(usuario)),
                this.Erro);

    /// <summary>Edita nome e e-mail. O perfil muda em <c>PUT {id}/role</c>.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] ProfileUpdateRequest request,
        CancellationToken ct) =>
        (await usuarios.AtualizarPerfilAsync(id, request.Name, request.Email, ct))
            .Match<IActionResult>(_ => Ok(), this.Erro);

    /// <summary>Exclui o usuário: a conta é desativada e nada é apagado.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> DeleteUser(Guid id, CancellationToken ct) =>
        (await usuarios.DesativarAsync(SolicitanteId, id, ct)).Match<IActionResult>(_ => NoContent(), this.Erro);

    /// <summary>Troca o perfil. Ninguém troca o próprio.</summary>
    [HttpPut("{id:guid}/role")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdateUserRole(Guid id, [FromBody] UserRoleRequest request,
        CancellationToken ct) =>
        (await usuarios.AlterarPerfilDeAcessoAsync(SolicitanteId, id, request.Role, ct))
            .Match<IActionResult>(_ => Ok(), this.Erro);

    /// <summary>Desativa uma conta. Ninguém desativa a própria.</summary>
    [HttpPost("{id:guid}/disable")]
    [ProducesResponseType(200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DisableUser(Guid id, CancellationToken ct) =>
        (await usuarios.DesativarAsync(SolicitanteId, id, ct)).Match<IActionResult>(_ => Ok(), this.Erro);

    /// <summary>Reativa uma conta desativada.</summary>
    [HttpPost("{id:guid}/enable")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> EnableUser(Guid id, CancellationToken ct) =>
        (await usuarios.ReativarAsync(id, ct)).Match<IActionResult>(_ => Ok(), this.Erro);
}
