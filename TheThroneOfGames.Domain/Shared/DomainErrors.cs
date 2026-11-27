namespace TheThroneOfGames.Domain.Shared;

/// <summary>Erro de negócio. A categoria (o tipo derivado) decide o status HTTP.</summary>
public abstract record DomainError(string Code, string Message);

/// <summary>Dado de entrada que fere uma regra.</summary>
public sealed record ValidationError(string Code, string Message) : DomainError(Code, Message);

/// <summary>A operação conflita com o estado atual.</summary>
public sealed record ConflictError(string Code, string Message) : DomainError(Code, Message);

public sealed record NotFoundError(string Code, string Message) : DomainError(Code, Message);

/// <summary>Quem pediu não tem permissão para a operação.</summary>
public sealed record ForbiddenError(string Code, string Message) : DomainError(Code, Message);

/// <summary>Não foi possível autenticar quem pediu.</summary>
public sealed record UnauthorizedError(string Code, string Message) : DomainError(Code, Message);

/// <summary>
/// Conflito detectado só no momento de gravar (índice único), quando duas operações
/// simultâneas passam pela checagem anterior.
/// </summary>
public sealed class ConcurrencyConflictException(string message, Exception innerException)
    : Exception(message, innerException);
