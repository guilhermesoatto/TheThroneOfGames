using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Infrastructure.Security;

namespace TheThroneOfGames.Infrastructure.Tests.Security;

[TestClass]
public class SenhaHasherPbkdf2Tests
{
    private readonly SenhaHasherPbkdf2 _hasher = new();
    private static readonly Senha Forte = Senha.Criar("Str0ng!Pass").Value;

    [TestMethod]
    public void Gerar_DeveProduzirHashVerificavelESemASenha()
    {
        var hash = _hasher.Gerar(Forte);

        Assert.IsTrue(_hasher.Verificar(hash, "Str0ng!Pass"));
        Assert.IsFalse(hash.Contains("Str0ng"));
    }

    [TestMethod]
    public void Gerar_DeveUsarUmSaltPorChamada()
    {
        Assert.AreNotEqual(_hasher.Gerar(Forte), _hasher.Gerar(Forte));
    }

    [TestMethod]
    public void Verificar_ComSenhaErrada_DeveNegar()
    {
        Assert.IsFalse(_hasher.Verificar(_hasher.Gerar(Forte), "outra"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("nao-e-base64!!")]
    [DataRow("YWJj")] // Base64 válido, tamanho errado
    public void Verificar_ComHashMalformado_DeveNegarSemLancar(string hash)
    {
        Assert.IsFalse(_hasher.Verificar(hash, "qualquer"));
    }

    [TestMethod]
    public void Verificar_DeveAceitarHashGeradoPeloCodigoAnterior()
    {
        // Gerado por UsuarioService.HashPassword antes da refatoração, com uma senha de teste.
        // Garante que as contas já cadastradas continuam entrando.
        const string hashAnterior =
            "AXZp91SNc0PHzSBpatPTdyY+LDn1UQyaBY6UANLXjGng5v+DJZGpU9Xj7dtFIMic3g==";

        Assert.IsTrue(_hasher.Verificar(hashAnterior, "Str0ng!Pass"));
    }
}
