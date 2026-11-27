using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheThroneOfGames.API.Http;
using TheThroneOfGames.API.Models.DTO;
using TheThroneOfGames.API.Services;
using TheThroneOfGames.Application.Identidade;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UsuarioController(UsuarioService usuarios, EmissorDeToken emissor) : ControllerBase
{
    private static readonly ValidationError CredenciaisObrigatorias =
        new("usuario.credenciais_obrigatorias", "E-mail e senha são obrigatórios.");

    [HttpPost("pre-register")]
    [AllowAnonymous]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> PreRegisterUser([FromBody] PreRegisterRequest request, CancellationToken ct) =>
        (await usuarios.PreCadastrarAsync(request.Name, request.Email, request.Password, ct)).Match<IActionResult>(
            // Sem serviço de e-mail nesta fase, o token volta na resposta (R10).
            activationToken => Ok(new { message = "E-mail de ativação enviado.", activationToken }),
            this.Erro);

    [HttpPost("activate")]
    [HttpGet("activate")]
    [AllowAnonymous]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> ActivateUser([FromQuery] string? activationToken, CancellationToken ct) =>
        (await usuarios.AtivarAsync(activationToken, ct)).Match<IActionResult>(
            _ => Ok(new { message = "Usuário ativado com sucesso." }), this.Erro);

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return this.Erro(CredenciaisObrigatorias);

        return (await usuarios.AutenticarAsync(request.Email, request.Password, ct)).Match<IActionResult>(
            usuario => Ok(new { token = emissor.Emitir(usuario), role = usuario.Perfil.NomeDoPapel() }),
            this.Erro);
    }

    [HttpGet("public-info")]
    [AllowAnonymous]
    public IActionResult PublicInfo() =>
        // Usado pelos healthchecks do Docker.
        Ok(new { message = "Public info" });

    /// <summary>Atualiza o perfil de quem está autenticado.</summary>
    [HttpPut("profile")]
    [Authorize]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> UpdateProfile([FromBody] ProfileUpdateRequest request, CancellationToken ct)
    {
        // O dono é identificado pelo ID: o e-mail do JWT fica desatualizado depois de uma troca.
        if (User.UsuarioId() is not { } usuarioId)
            return Unauthorized();

        return (await usuarios.AtualizarPerfilAsync(usuarioId, request.Name, request.Email, ct))
            .Match<IActionResult>(_ => Ok("Profile updated"), this.Erro);
    }
}
