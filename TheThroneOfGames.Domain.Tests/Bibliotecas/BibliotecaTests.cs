using TheThroneOfGames.Domain.Bibliotecas;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;
using static TheThroneOfGames.Domain.Tests.Catalogo.CenarioDoCatalogo;

namespace TheThroneOfGames.Domain.Tests.Bibliotecas;

[TestClass]
public class BibliotecaTests
{
    private static readonly Guid Dono = Guid.NewGuid();

    private static Biblioteca Vazia() => Biblioteca.Carregar(Dono, []);

    private static CotacaoDePreco Cotacao(Jogo jogo, params Promocao[] promocoes) =>
        PoliticaDePreco.CalcularPrecoVigente(jogo, promocoes, Agora);

    [TestMethod]
    public void Adquirir_DeveRegistrarOPrecoPagoEAPromocaoERegistrarOEvento() // R3
    {
        var jogo = NovoJogo(preco: 100m);
        var promocao = NovaPromocao(desconto: 20);
        var biblioteca = Vazia();

        var item = biblioteca.Adquirir(jogo, Cotacao(jogo, promocao), PerfilDeAcesso.Usuario, Agora).Value;

        Assert.AreEqual(Dono, item.UsuarioId);
        Assert.AreEqual(jogo.Id, item.JogoId);
        Assert.AreEqual(80m, item.PrecoPago.Valor);
        Assert.AreEqual(promocao.Id, item.PromocaoId);
        Assert.AreEqual(Agora.UtcDateTime, item.AdquiridoEm);
        Assert.IsTrue(biblioteca.Possui(jogo.Id));
        CollectionAssert.AreEqual(new[] { item }, biblioteca.ItensNovos.ToArray());
        var evento = biblioteca.EventosPendentes.Single();
        Assert.IsInstanceOfType<JogoAdquiridoEvent>(evento);
        Assert.AreEqual(Dono, evento.AggregateId);
        Assert.AreEqual(80m, evento.Payload["precoPago"]);
    }

    [TestMethod]
    public void OPrecoPago_NaoMudaQuandoOPrecoDoJogoMuda() // R3
    {
        var jogo = NovoJogo(preco: 100m);
        var biblioteca = Vazia();
        var item = biblioteca.Adquirir(jogo, Cotacao(jogo), PerfilDeAcesso.Usuario, Agora).Value;

        jogo.Atualizar(DadosDeJogo(preco: 150m), Agora);

        Assert.AreEqual(100m, item.PrecoPago.Valor);
    }

    [TestMethod]
    public void Adquirir_OMesmoJogoDuasVezes_DeveRecusar() // R4
    {
        var jogo = NovoJogo();
        var biblioteca = Vazia();
        biblioteca.Adquirir(jogo, Cotacao(jogo), PerfilDeAcesso.Usuario, Agora);

        var segunda = biblioteca.Adquirir(jogo, Cotacao(jogo), PerfilDeAcesso.Usuario, Agora);

        Assert.AreEqual(Biblioteca.JogoJaAdquirido, segunda.Error);
        Assert.AreEqual(1, biblioteca.Itens.Count);
    }

    [TestMethod]
    public void Adquirir_UmJogoJaCarregadoDaPersistencia_DeveRecusar()
    {
        var jogo = NovoJogo();
        var anterior = Vazia().Adquirir(jogo, Cotacao(jogo), PerfilDeAcesso.Usuario, Agora).Value;
        var carregada = Biblioteca.Carregar(Dono, [anterior]);

        var resultado = carregada.Adquirir(jogo, Cotacao(jogo), PerfilDeAcesso.Usuario, Agora);

        Assert.AreEqual(Biblioteca.JogoJaAdquirido, resultado.Error);
        Assert.AreEqual(0, carregada.ItensNovos.Count);
    }

    [TestMethod]
    public void Adquirir_JogoIndisponivel_DeveRecusar() // R5
    {
        var jogo = NovoJogo();
        jogo.Indisponibilizar(Agora);

        var resultado = Vazia().Adquirir(jogo, Cotacao(jogo), PerfilDeAcesso.Usuario, Agora);

        Assert.IsInstanceOfType<ConflictError>(resultado.Error);
    }

    [TestMethod]
    public void Adquirir_ComPerfilAdministrador_DeveRecusar() // R18
    {
        var jogo = NovoJogo();
        var biblioteca = Vazia();

        var resultado = biblioteca.Adquirir(jogo, Cotacao(jogo), PerfilDeAcesso.Administrador, Agora);

        Assert.IsInstanceOfType<ForbiddenError>(resultado.Error);
        Assert.AreEqual(0, biblioteca.Itens.Count);
        Assert.AreEqual(0, biblioteca.EventosPendentes.Count);
    }
}
