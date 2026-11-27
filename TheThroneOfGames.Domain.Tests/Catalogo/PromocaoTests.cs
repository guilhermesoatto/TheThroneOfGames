using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;
using static TheThroneOfGames.Domain.Tests.Catalogo.CenarioDoCatalogo;

namespace TheThroneOfGames.Domain.Tests.Catalogo;

[TestClass]
public class AlvoDaPromocaoTests
{
    [TestMethod]
    public void Criar_SemNenhumAlvo_DeveRecusar() // R6
    {
        Assert.IsTrue(AlvoDaPromocao.Criar(null, null, null).IsFailure);
        Assert.IsTrue(AlvoDaPromocao.Criar(["  "], [], [Guid.Empty]).IsFailure);
    }

    [TestMethod]
    public void Criar_DeveAparaEEliminarRepetidos()
    {
        var id = Guid.NewGuid();

        var alvo = AlvoDaPromocao.Criar([" RPG ", "rpg", ""], ["Aurora", "AURORA "], [id, id]).Value;

        CollectionAssert.AreEqual(new[] { "RPG" }, alvo.Categorias.ToArray());
        CollectionAssert.AreEqual(new[] { "Aurora" }, alvo.Fornecedores.ToArray());
        CollectionAssert.AreEqual(new[] { id }, alvo.JogoIds.ToArray());
    }

    [TestMethod]
    public void Abrange_DeveSerAUniaoDeCategoriaFornecedorEJogos() // os alvos podem ser misturados
    {
        var porCategoria = NovoJogo(nome: "A", genero: "Corrida", fornecedor: null);
        var porFornecedor = NovoJogo(nome: "B", genero: "Puzzle", fornecedor: "Estúdio Aurora");
        var escolhido = NovoJogo(nome: "C", genero: "RPG", fornecedor: "Outro");
        var fora = NovoJogo(nome: "D", genero: "RPG", fornecedor: "Outro");

        var alvo = AlvoDaPromocao.Criar(["corrida"], ["  ESTÚDIO AURORA "], [escolhido.Id]).Value;

        Assert.IsTrue(alvo.Abrange(porCategoria));
        Assert.IsTrue(alvo.Abrange(porFornecedor));
        Assert.IsTrue(alvo.Abrange(escolhido));
        Assert.IsFalse(alvo.Abrange(fora));
    }
}

[TestClass]
public class PromocaoTests
{
    [TestMethod]
    public void Criar_ComDadosValidos_DeveRegistrarOEvento()
    {
        var promocao = NovaPromocao();

        Assert.AreEqual(20, promocao.Desconto.Percentual);
        Assert.IsNull(promocao.EncerradaEm);
        Assert.IsInstanceOfType<PromocaoCriadaEvent>(promocao.EventosPendentes.Single());
    }

    [TestMethod]
    public void Criar_SemTitulo_DeveRecusar()
    {
        var resultado = Promocao.Criar(DadosDePromocao() with { Titulo = " " }, Agora);

        Assert.IsInstanceOfType<ValidationError>(resultado.Error);
    }

    [TestMethod]
    public void Criar_ComDescontoOuPeriodoInvalidos_DeveRecusar()
    {
        Assert.IsTrue(Promocao.Criar(DadosDePromocao(desconto: 140), Agora).IsFailure);
        Assert.IsTrue(Promocao.Criar(DadosDePromocao(inicio: Agora, fim: Agora), Agora).IsFailure);
    }

    [TestMethod]
    public void Alterar_DeveTrocarOsDadosERegistrarOEvento() // R16
    {
        var promocao = NovaPromocao();
        promocao.RetirarEventos();

        var resultado = promocao.Alterar(DadosDePromocao(desconto: 35, categorias: ["Corrida"]), Agora);

        Assert.IsTrue(resultado.IsSuccess);
        Assert.AreEqual(35, promocao.Desconto.Percentual);
        CollectionAssert.AreEqual(new[] { "Corrida" }, promocao.Alvo.Categorias.ToArray());
        Assert.IsInstanceOfType<PromocaoAlteradaEvent>(promocao.EventosPendentes.Single());
    }

    [TestMethod]
    public void Encerrar_DeveFazerAPromocaoDeixarDeValerNaHora() // R16: nada é apagado
    {
        var promocao = NovaPromocao();
        Assert.IsTrue(promocao.EstaVigente(Agora));

        var resultado = promocao.Encerrar(Agora);

        Assert.IsTrue(resultado.IsSuccess);
        Assert.IsFalse(promocao.EstaVigente(Agora));
        Assert.AreEqual(Agora, promocao.EncerradaEm);
        Assert.AreEqual("PromocaoEncerrada", promocao.EventosPendentes[^1].EventType);
    }

    [TestMethod]
    public void Encerrar_AntesDeComecar_DeveImpedirQueVenhaAValer()
    {
        var promocao = NovaPromocao(inicio: Agora.AddDays(2), fim: Agora.AddDays(5));

        promocao.Encerrar(Agora);

        Assert.IsFalse(promocao.EstaVigente(Agora.AddDays(3)));
    }

    [TestMethod]
    public void Encerrar_PromocaoJaEncerradaOuVencida_DeveRecusar()
    {
        var encerrada = NovaPromocao();
        encerrada.Encerrar(Agora);
        var vencida = NovaPromocao(inicio: Agora.AddDays(-5), fim: Agora.AddDays(-1));

        Assert.IsInstanceOfType<ConflictError>(encerrada.Encerrar(Agora).Error);
        Assert.IsInstanceOfType<ConflictError>(vencida.Encerrar(Agora).Error);
    }

    [TestMethod]
    public void Alterar_PromocaoEncerrada_DeveRecusar() // alterar não desfaz a exclusão
    {
        var promocao = NovaPromocao();
        promocao.Encerrar(Agora);

        var resultado = promocao.Alterar(DadosDePromocao(desconto: 50), Agora);

        Assert.IsInstanceOfType<ConflictError>(resultado.Error);
        Assert.AreEqual(20, promocao.Desconto.Percentual);
    }
}
