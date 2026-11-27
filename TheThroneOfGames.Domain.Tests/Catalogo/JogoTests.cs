using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;
using static TheThroneOfGames.Domain.Tests.Catalogo.CenarioDoCatalogo;

namespace TheThroneOfGames.Domain.Tests.Catalogo;

[TestClass]
public class JogoTests
{
    [TestMethod]
    public void Cadastrar_ComDadosValidos_DeveNascerDisponivelERegistrarOEvento()
    {
        var jogo = Jogo.Cadastrar(DadosDeJogo(nome: "  Cavaleiros do Código  "), Agora).Value;

        Assert.AreNotEqual(Guid.Empty, jogo.Id);
        Assert.AreEqual("Cavaleiros do Código", jogo.Nome);
        Assert.IsTrue(jogo.Disponivel);
        Assert.AreEqual(Agora.UtcDateTime, jogo.CriadoEm);
        var evento = jogo.EventosPendentes.Single();
        Assert.IsInstanceOfType<JogoCadastradoEvent>(evento);
        Assert.AreEqual(jogo.Id, evento.AggregateId);
        Assert.AreEqual("JogoCadastrado", evento.EventType);
    }

    [TestMethod]
    [DataRow("", "RPG")]
    [DataRow("   ", "RPG")]
    [DataRow("Jogo", "")]
    public void Cadastrar_SemNomeOuGenero_DeveRecusar(string nome, string genero)
    {
        var resultado = Jogo.Cadastrar(DadosDeJogo(nome: nome, genero: genero), Agora);

        Assert.IsInstanceOfType<ValidationError>(resultado.Error);
    }

    [TestMethod]
    public void Cadastrar_ComTextoMaiorQueOLimite_DeveRecusar()
    {
        Assert.IsTrue(Jogo.Cadastrar(DadosDeJogo(nome: new string('a', 101)), Agora).IsFailure);
        Assert.IsTrue(Jogo.Cadastrar(DadosDeJogo(genero: new string('a', 51)), Agora).IsFailure);
        Assert.IsTrue(Jogo.Cadastrar(DadosDeJogo(fornecedor: new string('a', 101)), Agora).IsFailure);
    }

    [TestMethod]
    public void Cadastrar_ComPrecoNegativo_DeveRecusar()
    {
        Assert.IsTrue(Jogo.Cadastrar(DadosDeJogo(preco: -0.40m), Agora).IsFailure);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("   ")]
    public void Cadastrar_SemFornecedor_DeveAceitar(string? fornecedor)
    {
        var jogo = Jogo.Cadastrar(DadosDeJogo(fornecedor: fornecedor), Agora).Value;

        Assert.IsNull(jogo.Fornecedor);
    }

    [TestMethod]
    public void Atualizar_NaoDeveMudarADisponibilidade() // R17 e F12
    {
        var jogo = NovoJogo();
        jogo.Indisponibilizar(Agora);

        var resultado = jogo.Atualizar(DadosDeJogo(nome: "Outro Nome", preco: 55m), Agora.AddHours(1));

        Assert.IsTrue(resultado.IsSuccess);
        Assert.IsFalse(jogo.Disponivel);
        Assert.AreEqual("Outro Nome", jogo.Nome);
        Assert.AreEqual(55m, jogo.Preco.Valor);
        Assert.IsNotNull(jogo.AtualizadoEm);
    }

    [TestMethod]
    public void Atualizar_ComDadoInvalido_NaoDeveAlterarNada()
    {
        var jogo = NovoJogo(preco: 100m);

        var resultado = jogo.Atualizar(DadosDeJogo(nome: "Novo", preco: -1m), Agora);

        Assert.IsTrue(resultado.IsFailure);
        Assert.AreEqual("Cavaleiros do Código", jogo.Nome);
        Assert.AreEqual(100m, jogo.Preco.Valor);
    }

    [TestMethod]
    public void IndisponibilizarEDisponibilizar_DevemRegistrarUmEventoPorMudanca()
    {
        var jogo = NovoJogo();
        jogo.RetirarEventos();

        jogo.Indisponibilizar(Agora);
        jogo.Indisponibilizar(Agora);
        jogo.Disponibilizar(Agora);
        jogo.Disponibilizar(Agora);

        CollectionAssert.AreEqual(new[] { "JogoIndisponibilizado", "JogoDisponibilizado" },
            jogo.EventosPendentes.Select(e => e.EventType).ToArray());
        Assert.IsTrue(jogo.Disponivel);
    }
}
