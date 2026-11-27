using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Tests.Catalogo;

[TestClass]
public class PrecoTests
{
    [TestMethod]
    [DataRow("0")]
    [DataRow("59.90")]
    [DataRow("1000.01")]
    [DataRow("250000")] // R8: não há valor máximo
    public void Criar_ComValorDeZeroParaCima_DeveAceitar(string texto)
    {
        var resultado = Preco.Criar(Decimal(texto));

        Assert.IsTrue(resultado.IsSuccess);
        Assert.AreEqual(Decimal(texto), resultado.Value.Valor);
    }

    [TestMethod]
    [DataRow("-0.01")]
    [DataRow("-0.40")] // F11: era aceito pela validação antiga
    [DataRow("-100")]
    public void Criar_ComValorNegativo_DeveRecusar(string texto)
    {
        var resultado = Preco.Criar(Decimal(texto));

        Assert.IsTrue(resultado.IsFailure);
        Assert.IsInstanceOfType<ValidationError>(resultado.Error);
    }

    [TestMethod]
    public void Criar_ComMaisDeDuasCasasDecimais_DeveRecusar()
    {
        Assert.IsTrue(Preco.Criar(10.005m).IsFailure);
    }

    [TestMethod]
    public void Criar_AcimaDoQueOBancoArmazena_DeveRecusarEmVezDeFalharAoSalvar()
    {
        Assert.IsTrue(Preco.Criar(10_000_000_000_000_000m).IsFailure);
    }

    [TestMethod]
    [DataRow("100.00", 20, "80.00")]
    [DataRow("10.50", 15, "8.93")]  // R15: 8,925 sobe (o arredondamento bancário daria 8,92)
    [DataRow("59.90", 33, "40.13")]
    [DataRow("0", 50, "0")]
    public void AplicarDesconto_DeveArredondarAoCentavoComMeioParaCima(string preco, int percentual, string esperado)
    {
        var comDesconto = Preco.Criar(Decimal(preco)).Value.AplicarDesconto(Desconto.Criar(percentual).Value);

        Assert.AreEqual(Decimal(esperado), comDesconto.Valor);
    }

    private static decimal Decimal(string texto) =>
        decimal.Parse(texto, System.Globalization.CultureInfo.InvariantCulture);
}

[TestClass]
public class DescontoTests
{
    [TestMethod]
    [DataRow(1)]
    [DataRow(90)]
    public void Criar_DentroDaFaixa_DeveAceitar(int percentual)
    {
        Assert.AreEqual(percentual, Desconto.Criar(percentual).Value.Percentual);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(91)]
    [DataRow(-40)] // F11
    [DataRow(140)] // F11
    public void Criar_ForaDe1A90_DeveRecusar(int percentual)
    {
        var resultado = Desconto.Criar(percentual);

        Assert.IsTrue(resultado.IsFailure);
        Assert.IsInstanceOfType<ValidationError>(resultado.Error);
    }
}

[TestClass]
public class PeriodoDeVigenciaTests
{
    private static readonly DateTimeOffset Inicio = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Fim = new(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Criar_ComFimNaoPosteriorAoInicio_DeveRecusar()
    {
        Assert.IsTrue(PeriodoDeVigencia.Criar(Inicio, Inicio).IsFailure);
        Assert.IsTrue(PeriodoDeVigencia.Criar(Fim, Inicio).IsFailure);
    }

    [TestMethod]
    public void Contem_DeveIncluirOInicioEExcluirOFim()
    {
        var periodo = PeriodoDeVigencia.Criar(Inicio, Fim).Value;

        Assert.IsFalse(periodo.Contem(Inicio.AddTicks(-1)));
        Assert.IsTrue(periodo.Contem(Inicio));
        Assert.IsTrue(periodo.Contem(Fim.AddTicks(-1)));
        Assert.IsFalse(periodo.Contem(Fim));
    }

    [TestMethod]
    public void Criar_DeveGuardarOsInstantesEmUtc()
    {
        var emBrasilia = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.FromHours(-3));

        var periodo = PeriodoDeVigencia.Criar(emBrasilia, Fim).Value;

        Assert.AreEqual(TimeSpan.Zero, periodo.Inicio.Offset);
        Assert.AreEqual(emBrasilia.UtcDateTime, periodo.Inicio.UtcDateTime);
    }
}
