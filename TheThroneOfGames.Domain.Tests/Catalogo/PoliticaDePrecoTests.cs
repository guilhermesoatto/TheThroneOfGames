using TheThroneOfGames.Domain.Catalogo;
using static TheThroneOfGames.Domain.Tests.Catalogo.CenarioDoCatalogo;

namespace TheThroneOfGames.Domain.Tests.Catalogo;

[TestClass]
public class PoliticaDePrecoTests
{
    [TestMethod]
    public void SemPromocao_OPrecoVigenteEOPrecoDoJogo()
    {
        var cotacao = PoliticaDePreco.CalcularPrecoVigente(NovoJogo(preco: 100m), [], Agora);

        Assert.AreEqual(100m, cotacao.Preco.Valor);
        Assert.IsNull(cotacao.PromocaoId);
    }

    [TestMethod]
    public void ComVariasVigentes_ValeOMaiorDescontoSemSomar() // R7
    {
        var vinte = NovaPromocao(desconto: 20);
        var trinta = NovaPromocao(desconto: 30, categorias: null, fornecedores: ["Estúdio Aurora"]);

        var cotacao = PoliticaDePreco.CalcularPrecoVigente(NovoJogo(preco: 100m), [vinte, trinta], Agora);

        Assert.AreEqual(70m, cotacao.Preco.Valor);
        Assert.AreEqual(trinta.Id, cotacao.PromocaoId);
    }

    [TestMethod]
    public void IgnoraPromocoesForaDaVigenciaEncerradasOuDeOutroAlvo()
    {
        var futura = NovaPromocao(desconto: 50, inicio: Agora.AddDays(1), fim: Agora.AddDays(2));
        var vencida = NovaPromocao(desconto: 60, inicio: Agora.AddDays(-3), fim: Agora);
        var encerrada = NovaPromocao(desconto: 70);
        encerrada.Encerrar(Agora);
        var outroAlvo = NovaPromocao(desconto: 80, categorias: ["Corrida"]);

        var cotacao = PoliticaDePreco.CalcularPrecoVigente(
            NovoJogo(preco: 100m), [futura, vencida, encerrada, outroAlvo], Agora);

        Assert.AreEqual(100m, cotacao.Preco.Valor);
        Assert.IsNull(cotacao.PromocaoId);
    }

    [TestMethod]
    public void PromocaoPorCategoria_ValeParaJogoCadastradoDepois() // R6
    {
        var promocao = NovaPromocao(desconto: 25, categorias: ["RPG"]);

        var cadastradoDepois = NovoJogo(nome: "Masmorra", genero: "rpg", preco: 40m);

        Assert.AreEqual(30m, PoliticaDePreco.CalcularPrecoVigente(cadastradoDepois, [promocao], Agora).Preco.Valor);
    }
}
