using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Identidade;

/// <summary>Senha informada que atende à política. Só o hash dela é guardado.</summary>
public sealed record Senha
{
    public const int TamanhoMinimo = 8;

    private Senha(string valor) => Valor = valor;

    public string Valor { get; }

    public static Result<Senha> Criar(string? texto)
    {
        var senha = texto ?? string.Empty;
        var faltando = new List<string>();

        if (senha.Length < TamanhoMinimo) faltando.Add($"pelo menos {TamanhoMinimo} caracteres");
        if (!senha.Any(char.IsLetter)) faltando.Add("uma letra");
        if (!senha.Any(char.IsDigit)) faltando.Add("um número");
        if (!senha.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c))) faltando.Add("um caractere especial");

        return faltando.Count == 0
            ? new Senha(senha)
            : new ValidationError("senha.fraca", $"A senha precisa de {Enumerar(faltando)}.");
    }

    // "a", "a e b" ou "a, b e c".
    private static string Enumerar(List<string> itens) =>
        itens.Count == 1 ? itens[0] : $"{string.Join(", ", itens[..^1])} e {itens[^1]}";

    // O ToString padrão de um record mostraria o valor.
    public override string ToString() => "Senha { *** }";
}

/// <summary>Porta para o algoritmo de hash, implementada pela infraestrutura.</summary>
public interface ISenhaHasher
{
    string Gerar(Senha senha);

    bool Verificar(string hash, string senhaInformada);
}
