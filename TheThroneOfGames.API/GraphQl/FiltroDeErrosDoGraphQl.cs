using HotChocolate;
using HotChocolate.Execution;

namespace TheThroneOfGames.API.GraphQl;

/// <summary>
/// O GraphQL trata as exceções por conta própria, sem passar pelo ExceptionMiddleware. Aqui a
/// falha inesperada vai para o log, e todo erro leva o correlationId da requisição. O cliente não
/// recebe o detalhe da exceção.
/// </summary>
public sealed class FiltroDeErrosDoGraphQl(IHttpContextAccessor acesso, ILogger<FiltroDeErrosDoGraphQl> logger)
    : IErrorFilter
{
    public IError OnError(IError error)
    {
        // O CorrelationId entra no registro pelo contexto de log da requisição.
        if (error.Exception is { } excecao and not GraphQLException)
            logger.LogError(excecao, "Erro inesperado no GraphQL");

        return acesso.HttpContext?.Items["CorrelationId"] is string correlationId
            ? ErrorBuilder.FromError(error).SetExtension("correlationId", correlationId).Build()
            : error;
    }
}
