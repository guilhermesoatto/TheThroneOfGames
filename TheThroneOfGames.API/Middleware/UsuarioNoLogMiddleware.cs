using Serilog;
using Serilog.Context;
using TheThroneOfGames.API.Http;

namespace TheThroneOfGames.API.Middleware;

/// <summary>
/// Anexa o ID de quem está autenticado a todos os logs da requisição. Só o ID: nome, e-mail e
/// token não vão para o log.
/// </summary>
public class UsuarioNoLogMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.User.UsuarioId() is not { } usuarioId)
        {
            await next(context);
            return;
        }

        using (LogContext.PushProperty("UserId", usuarioId))
        {
            await next(context);
        }
    }

    /// <summary>Campos do resumo que o Serilog registra ao fim de cada requisição.</summary>
    public static void EnriquecerResumo(IDiagnosticContext resumo, HttpContext http)
    {
        resumo.Set("TraceId", ProblemaPadrao.TraceId(http));
        if (http.User.UsuarioId() is { } usuarioId)
            resumo.Set("UserId", usuarioId);
    }
}
