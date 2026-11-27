using TheThroneOfGames.Application.Abstractions;

namespace TheThroneOfGames.API.Services;

/// <summary>Lê o ID definido pelo CorrelationIdMiddleware. Fora de uma requisição, é o startup.</summary>
public sealed class ContextoDeCorrelacaoHttp(IHttpContextAccessor accessor) : IContextoDeCorrelacao
{
    public string CorrelationId =>
        accessor.HttpContext?.Items["CorrelationId"]?.ToString() ?? "startup";
}
