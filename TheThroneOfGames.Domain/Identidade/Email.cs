using System.Text.RegularExpressions;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Identidade;

/// <summary>E-mail na forma canônica: aparado e em minúsculas (R2).</summary>
public sealed partial record Email
{
    public const int TamanhoMaximo = 100;

    private Email(string valor) => Valor = valor;

    public string Valor { get; }

    public static Result<Email> Criar(string? texto)
    {
        var normalizado = (texto ?? string.Empty).Trim().ToLowerInvariant();

        if (normalizado.Length > TamanhoMaximo || !Formato().IsMatch(normalizado))
            return new ValidationError("email.invalido", "E-mail inválido.");

        return new Email(normalizado);
    }

    /// <summary>Reconstrói um valor já validado. Uso exclusivo da persistência.</summary>
    public static Email Restaurar(string valor) => new(valor);

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex Formato();
}
