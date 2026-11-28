using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Tests.Identidade;

[TestClass]
public class EmailTests
{
    [TestMethod]
    public void Criar_DeveAparaEPassarParaMinusculas() // R2
    {
        Assert.AreEqual("geralt@rivia.test", Email.Criar("  Geralt@Rivia.TEST ").Value.Valor);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("sem-arroba")]
    [DataRow("sem@dominio")]
    [DataRow("com espaco@fcg.test")]
    [DataRow("dois@@fcg.test")]
    public void Criar_ComFormatoInvalido_DeveRecusar(string? texto)
    {
        Assert.IsInstanceOfType<ValidationError>(Email.Criar(texto).Error);
    }

    [TestMethod]
    public void Criar_AcimaDe100Caracteres_DeveRecusar()
    {
        Assert.IsTrue(Email.Criar(new string('a', 92) + "@fcg.test").IsFailure);
    }

    [TestMethod]
    public void DoisEmailsComOMesmoValor_SaoIguais()
    {
        Assert.AreEqual(Email.Criar("A@fcg.test").Value, Email.Criar("a@fcg.test").Value);
    }
}

[TestClass]
public class SenhaTests
{
    [TestMethod]
    public void Criar_ComLetraNumeroEEspecial_DeveAceitar()
    {
        Assert.AreEqual("Str0ng!Pass", Senha.Criar("Str0ng!Pass").Value.Valor);
    }

    [TestMethod]
    [DataRow("sh0rt!a", "8 caracteres")]
    [DataRow("onlyletters", "um número")]
    [DataRow("12345678", "uma letra")]
    [DataRow("letters1234", "um caractere especial")]
    [DataRow("letters!!!!", "um número")]
    [DataRow("1234!!!!", "uma letra")]
    [DataRow("com espaco 1", "um caractere especial")]
    public void Criar_ComSenhaFraca_DeveDizerOQueFalta(string senha, string trecho)
    {
        var erro = Senha.Criar(senha).Error;

        Assert.IsInstanceOfType<ValidationError>(erro);
        StringAssert.Contains(erro.Message, trecho);
    }

    [TestMethod]
    [DataRow("1234!!!!", "A senha precisa de uma letra.")]
    [DataRow("12345678", "A senha precisa de uma letra e um caractere especial.")]
    [DataRow("abc", "A senha precisa de pelo menos 8 caracteres, um número e um caractere especial.")]
    public void Criar_ComSenhaFraca_DeveEscreverUmaFraseCompleta(string senha, string mensagem)
    {
        Assert.AreEqual(mensagem, Senha.Criar(senha).Error.Message);
    }

    [TestMethod]
    public void ToString_NaoDeveRevelarASenha() // nunca vai para o log
    {
        var senha = Senha.Criar("Str0ng!Pass").Value;

        Assert.IsFalse(senha.ToString().Contains("Str0ng"));
    }
}
