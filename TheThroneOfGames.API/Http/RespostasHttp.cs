using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.API.Http;

public static class RespostasHttp
{
    /// <summary>Converte um erro de domínio em problem+json, com o status da categoria.</summary>
    public static IActionResult Erro(this ControllerBase controller, DomainError erro)
    {
        var status = erro switch
        {
            UnauthorizedError => StatusCodes.Status401Unauthorized,
            ForbiddenError => StatusCodes.Status403Forbidden,
            NotFoundError => StatusCodes.Status404NotFound,
            ConflictError => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        var problem = new ProblemDetails { Status = status, Title = erro.Message };
        problem.Extensions["code"] = erro.Code;
        problem.Extensions["correlationId"] = controller.HttpContext.Items["CorrelationId"];

        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }

    /// <summary>ID de quem está autenticado, lido do claim <c>sub</c> do JWT.</summary>
    public static Guid? UsuarioId(this ClaimsPrincipal principal)
    {
        var sub = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? principal.FindFirst("sub")?.Value;
        return Guid.TryParse(sub, out var id) ? id : null;
    }
}
