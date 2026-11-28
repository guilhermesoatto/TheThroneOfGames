using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheThroneOfGames.API.Http;
using TheThroneOfGames.API.Models.DTO;
using TheThroneOfGames.API.Services;
using TheThroneOfGames.API.Swagger;
using TheThroneOfGames.API.Telemetry;
using TheThroneOfGames.Application.Identidade;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.API.Controllers;

[Route("api/usuario")]
[ApiController]
[Tags(Secoes.Conta)]
public class UsuarioController(UsuarioService usuarios, EmissorDeToken emissor, IConfiguration configuration)
    : ControllerBase
{
    private static readonly ValidationError CredenciaisObrigatorias =
        new("usuario.credenciais_obrigatorias", "E-mail e senha são obrigatórios.");

    /// <summary>Cria a conta de um usuário comum, que fica pendente até a ativação.</summary>
    [HttpPost("pre-register")]
    [AllowAnonymous]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> PreRegisterUser([FromBody] PreRegisterRequest request, CancellationToken ct) =>
        (await usuarios.PreCadastrarAsync(request.Name, request.Email, request.Password, ct))
            .Match<IActionResult>(RespostaDoPreCadastro, this.Erro);

    // Não há serviço de e-mail nesta fase. O token só volta na resposta quando a configuração
    // permite, o que se destina ao ambiente de demonstração (R10).
    private IActionResult RespostaDoPreCadastro(string activationToken) =>
        configuration.GetValue<bool>("Activation:ExposeTokenInResponse")
            ? Ok(new { message = "Cadastro recebido. Ative a conta com o token abaixo.", activationToken })
            : Ok(new { message = "Cadastro recebido. O envio do token por e-mail não está integrado nesta fase." });

    /// <summary>Ativa a conta. O token vale uma única vez.</summary>
    /// <param name="activationToken">Token devolvido pelo cadastro.</param>
    /// <param name="ct"></param>
    [HttpPost("activate")]
    [HttpGet("activate")]
    [AllowAnonymous]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> ActivateUser([FromQuery] string? activationToken, CancellationToken ct) =>
        (await usuarios.AtivarAsync(activationToken, ct)).Match<IActionResult>(
            _ => Ok(new { message = "Usuário ativado com sucesso." }), this.Erro);

    /// <summary>Autentica e devolve o JWT, válido por 2 horas.</summary>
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
            erro =>
            {
                MetricasDeNegocio.LoginsRecusados.Inc();
                return this.Erro(erro);
            });
    }

    /// <summary>Resposta pública, usada para conferir se a API está no ar.</summary>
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
