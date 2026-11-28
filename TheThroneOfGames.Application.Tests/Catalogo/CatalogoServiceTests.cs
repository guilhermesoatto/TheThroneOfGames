using Moq;
using TheThroneOfGames.Application.Catalogo;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Application.Tests.Catalogo;

[TestClass]
public class CatalogoServiceTests
{
    private readonly Mock<IJogoRepository> _jogos = new();
    private readonly Mock<IPromocaoRepository> _promocoes = new();

    private CatalogoService Servico() => new(_jogos.Object, _promocoes.Object, new RelogioFixo());

    [TestMethod]
    public async Task Consultar_DeveCalcularOPrecoVigenteCarregandoAsPromocoesUmaVez()
    {
        var jogos = new[] { "A", "B" }
            .Select(nome => Jogo.Cadastrar(new DadosDoJogo(nome, "RPG", null, null, 100m), RelogioFixo.Agora).Value)
            .ToList();
        var promocao = Promocao.Criar(new DadosDaPromocao("Semana", null, 10, RelogioFixo.Agora.AddDays(-1),
            RelogioFixo.Agora.AddDays(1), ["RPG"], null, null), RelogioFixo.Agora).Value;
        _jogos.Setup(r => r.BuscarDisponiveisAsync(It.IsAny<FiltroDoCatalogo>(), It.IsAny<Paginacao>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((FiltroDoCatalogo _, Paginacao p, CancellationToken _) => new Pagina<Jogo>(jogos, p, 7));
        _promocoes.Setup(r => r.ListarVigentesAsync(RelogioFixo.Agora, It.IsAny<CancellationToken>()))
            .ReturnsAsync([promocao]);

        var pagina = (await Servico().ConsultarAsync(new FiltroDoCatalogo(), 1, 3)).Value;

        Assert.AreEqual(3, pagina.TotalDePaginas);
        CollectionAssert.AreEqual(new[] { 90m, 90m }, pagina.Itens.Select(i => i.Cotacao.Preco.Valor).ToArray());
        Assert.AreEqual(10, pagina.Itens[0].Cotacao.DescontoPercentual);
        _promocoes.Verify(r => r.ListarVigentesAsync(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestMethod]
    [DataRow(0, 20)]
    [DataRow(1, 0)]
    [DataRow(1, 101)]
    [DataRow(int.MaxValue, 100)]
    public async Task Consultar_ComPaginacaoInvalida_DeveRecusarSemConsultar(int pagina, int tamanho)
    {
        var resultado = await Servico().ConsultarAsync(new FiltroDoCatalogo(), pagina, tamanho);

        Assert.IsInstanceOfType<ValidationError>(resultado.Error);
        _jogos.VerifyNoOtherCalls();
    }
}
