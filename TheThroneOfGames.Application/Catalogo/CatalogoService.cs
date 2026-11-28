using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Application.Catalogo;

public sealed record JogoComPreco(Jogo Jogo, CotacaoDePreco Cotacao);

/// <summary>Consulta do catálogo visto pelo usuário: jogos disponíveis com o preço vigente.</summary>
public class CatalogoService(IJogoRepository jogos, IPromocaoRepository promocoes, TimeProvider relogio)
{
    public async Task<Result<Pagina<JogoComPreco>>> ConsultarAsync(FiltroDoCatalogo filtro, int pagina, int tamanho,
        CancellationToken ct = default)
    {
        var paginacao = Paginacao.Criar(pagina, tamanho);
        if (paginacao.IsFailure) return paginacao.Error;

        var encontrados = await jogos.BuscarDisponiveisAsync(filtro, paginacao.Value, ct);

        // As promoções vigentes são carregadas uma vez para a página inteira.
        var agora = relogio.GetUtcNow();
        var vigentes = await promocoes.ListarVigentesAsync(agora, ct);

        return encontrados.Converter(jogo =>
            new JogoComPreco(jogo, PoliticaDePreco.CalcularPrecoVigente(jogo, vigentes, agora)));
    }
}
