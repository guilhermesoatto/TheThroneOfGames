using System.Text;

namespace TheThroneOfGames.Domain.Shared;

/// <summary>Regras de texto usadas pelas entidades.</summary>
public static class Texto
{
    public static string Aparar(string? texto) => (texto ?? string.Empty).Trim().Normalize(NormalizationForm.FormC);

    /// <summary>Compara ignorando maiúsculas e espaços nas pontas.</summary>
    public static bool Iguais(string? a, string? b) =>
        string.Equals(Aparar(a), Aparar(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>Texto obrigatório, aparado e dentro do limite.</summary>
    public static Result<string> Obrigatorio(string? texto, int maximo, string codigo, string campo)
    {
        var aparado = Aparar(texto);
        if (aparado.Length == 0)
            return new ValidationError($"{codigo}.obrigatorio", $"{campo} é obrigatório.");

        return aparado.Length <= maximo
            ? aparado
            : new ValidationError($"{codigo}.longo", $"{campo} aceita no máximo {maximo} caracteres.");
    }

    /// <summary>Texto opcional: vazio vira nulo.</summary>
    public static Result<string?> Opcional(string? texto, int maximo, string codigo, string campo)
    {
        var aparado = Aparar(texto);
        if (aparado.Length > maximo)
            return new ValidationError($"{codigo}.longo", $"{campo} aceita no máximo {maximo} caracteres.");

        return Result<string?>.Success(aparado.Length == 0 ? null : aparado);
    }
}
