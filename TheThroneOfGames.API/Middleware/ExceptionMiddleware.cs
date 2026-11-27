using System.Diagnostics;
using System.Net;

namespace TheThroneOfGames.API.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext httpContext)
    {
        try
        {
            await _next(httpContext);
        }
        catch (Exception ex)
        {
            var correlationId = httpContext.Items["CorrelationId"]?.ToString();
            var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;
            _logger.LogError(ex,
                "Erro em {Aggregate}.{Action} | TraceId={TraceId} | CorrelationId={CorrelationId} | Path={Path}",
                "TheThroneOfGames.API", "UnhandledException", traceId, correlationId, httpContext.Request.Path);

            // Resposta já enviada em parte: não há como trocar o status.
            if (httpContext.Response.HasStarted) throw;

            httpContext.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            // O detalhe da exceção fica só no log; o cliente recebe os IDs para localizá-lo.
            var problem = new
            {
                title = "Ocorreu um erro inesperado.",
                status = httpContext.Response.StatusCode,
                traceId,
                correlationId
            };
            await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
        }
    }
}
