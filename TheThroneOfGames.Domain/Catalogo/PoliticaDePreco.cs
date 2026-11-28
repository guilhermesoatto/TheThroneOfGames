namespace TheThroneOfGames.Domain.Catalogo;

/// <summary>Preço a pagar em um instante e a promoção que o definiu, se houver.</summary>
public sealed record CotacaoDePreco(Preco Preco, Guid? PromocaoId, int? DescontoPercentual = null);

/// <summary>Serviço de domínio: cruza um jogo com as promoções.</summary>
public static class PoliticaDePreco
{
    /// <summary>Entre as promoções vigentes que alcançam o jogo, vale o maior desconto, sem somar (R7).</summary>
    public static CotacaoDePreco CalcularPrecoVigente(Jogo jogo, IEnumerable<Promocao> promocoes, DateTimeOffset agora)
    {
        var melhor = promocoes
            .Where(promocao => promocao.EstaVigente(agora) && promocao.Abrange(jogo))
            .OrderByDescending(promocao => promocao.Desconto.Percentual)
            .ThenBy(promocao => promocao.Id)
            .FirstOrDefault();

        return melhor is null
            ? new CotacaoDePreco(jogo.Preco, null)
            : new CotacaoDePreco(jogo.Preco.AplicarDesconto(melhor.Desconto), melhor.Id, melhor.Desconto.Percentual);
    }
}
