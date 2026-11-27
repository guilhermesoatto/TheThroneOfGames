using System.Security.Cryptography;
using TheThroneOfGames.Domain.Identidade;

namespace TheThroneOfGames.Infrastructure.Security;

/// <summary>
/// PBKDF2 com SHA-256. Formato em Base64: 1 byte de versão, 16 de salt e 32 de hash. É o mesmo
/// formato já gravado, então as senhas existentes continuam valendo.
/// </summary>
public sealed class SenhaHasherPbkdf2 : ISenhaHasher
{
    private const byte Versao = 0x01;
    private const int TamanhoDoSalt = 16;
    private const int TamanhoDoHash = 32;
    private const int Iteracoes = 100_000;

    public string Gerar(Senha senha)
    {
        var salt = RandomNumberGenerator.GetBytes(TamanhoDoSalt);
        byte[] resultado = [Versao, .. salt, .. Derivar(senha.Valor, salt)];
        return Convert.ToBase64String(resultado);
    }

    public bool Verificar(string hash, string senhaInformada)
    {
        var bytes = new byte[1 + TamanhoDoSalt + TamanhoDoHash];
        if (!Convert.TryFromBase64String(hash, bytes, out var lidos) || lidos != bytes.Length || bytes[0] != Versao)
            return false;

        var calculado = Derivar(senhaInformada, bytes.AsSpan(1, TamanhoDoSalt).ToArray());

        // Comparação em tempo constante: o tempo não revela quantos bytes coincidiram.
        return CryptographicOperations.FixedTimeEquals(calculado, bytes.AsSpan(1 + TamanhoDoSalt));
    }

    private static byte[] Derivar(string senha, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(senha, salt, Iteracoes, HashAlgorithmName.SHA256, TamanhoDoHash);
}
