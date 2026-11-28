using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TheThroneOfGames.API.Http;

/// <summary>Campos que toda resposta de erro leva, para achar a requisição no log.</summary>
public static class ProblemaPadrao
{
    public static void Completar(ProblemDetails problem, HttpContext http)
    {
        problem.Extensions["correlationId"] = http.Items["CorrelationId"]?.ToString();
        problem.Extensions["traceId"] = TraceId(http);
    }

    public static string TraceId(HttpContext http) =>
        Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier;
}
