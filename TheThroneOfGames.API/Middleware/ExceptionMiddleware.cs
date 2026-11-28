using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using TheThroneOfGames.API.Http;
using TheThroneOfGames.Domain.Shared;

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
        catch (ConcurrencyConflictException ex) when (!httpContext.Response.HasStarted)
        {
            // Duas requisições simultâneas: o índice único do banco recusou a segunda. A exceção não vai
            // para o log, porque a mensagem do SQL Server repete o valor duplicado, como um e-mail.
            _logger.LogWarning("Conflito ao gravar: {Motivo}", ex.Message);

            var conflito = new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = ex.Message };
            ProblemaPadrao.Completar(conflito, httpContext);
            conflito.Extensions["code"] = "conflito.gravacao_simultanea";

            httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
            await httpContext.Response.WriteAsJsonAsync(conflito, options: null, contentType: "application/problem+json");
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
