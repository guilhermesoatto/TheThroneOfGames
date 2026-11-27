using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheThroneOfGames.API.Http;
using TheThroneOfGames.Domain.Identidade;

namespace TheThroneOfGames.API.Controllers.Base;

[ApiController]
[Route("api/admin/[controller]")]
[Authorize(Roles = PerfisDeAcesso.PapelAdministrador)]
public abstract class AdminControllerBase : ControllerBase
{
    /// <summary>ID do administrador que fez a requisição.</summary>
    protected Guid SolicitanteId => User.UsuarioId() ?? Guid.Empty;
}
