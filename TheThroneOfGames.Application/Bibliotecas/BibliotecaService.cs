using TheThroneOfGames.Application.Abstractions;
using TheThroneOfGames.Application.Catalogo;
using TheThroneOfGames.Domain.Bibliotecas;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Application.Bibliotecas;

public sealed record ItemComJogo(ItemDaBiblioteca Item, Jogo Jogo);

/// <summary>Casos de uso da biblioteca de jogos adquiridos.</summary>
public class BibliotecaService(
    IBibliotecaRepository bibliotecas,
    IJogoRepository jogos,
    IPromocaoRepository promocoes,
    IUsuarioRepository usuarios,
    CatalogoService catalogo,
    IPublicadorDeEventos eventos,
    TimeProvider relogio)
{
    /// <summary>Aquisição imediata, pelo preço vigente no momento (R3).</summary>
    public async Task<Result<ItemComJogo>> AdquirirAsync(Guid usuarioId, Guid jogoId, CancellationToken ct = default)
    {
        // O perfil vem do cadastro, não do JWT: quem virou Administrador deixa de adquirir na hora (R18).
        var usuario = await usuarios.ObterPorIdAsync(usuarioId, ct);
        if (usuario is null) return Usuario.NaoEncontrado;

        var jogo = await jogos.ObterPorIdAsync(jogoId, ct);
        if (jogo is null) return Jogo.NaoEncontrado;

        var agora = relogio.GetUtcNow();
        var cotacao = PoliticaDePreco.CalcularPrecoVigente(jogo, await promocoes.ListarVigentesAsync(agora, ct), agora);

        var biblioteca = await bibliotecas.ObterAsync(usuarioId, ct);
        var aquisicao = biblioteca.Adquirir(jogo, cotacao, usuario.Perfil, agora);
        if (aquisicao.IsFailure) return aquisicao.Error;

        await bibliotecas.SalvarAsync(biblioteca, ct);
        await eventos.PublicarEventosDeAsync(biblioteca, ct);
        return new ItemComJogo(aquisicao.Value, jogo);
    }

    /// <summary>Os jogos do usuário, inclusive os que saíram do catálogo (R5).</summary>
    public async Task<IReadOnlyList<ItemComJogo>> ListarAsync(Guid usuarioId, CancellationToken ct = default)
    {
        var biblioteca = await bibliotecas.ObterAsync(usuarioId, ct);
        if (biblioteca.Itens.Count == 0) return [];

        // Busca só os jogos da biblioteca (corrige F8: antes se carregavam as tabelas inteiras).
        var porId = (await jogos.ObterPorIdsAsync(biblioteca.Itens.Select(i => i.JogoId).ToList(), ct))
            .ToDictionary(j => j.Id);

        return biblioteca.Itens.Select(item => new ItemComJogo(item, porId[item.JogoId])).ToList();
    }

    /// <summary>Catálogo sem os jogos que o usuário já tem.</summary>
    public async Task<Result<Pagina<JogoComPreco>>> ListarDisponiveisAsync(Guid usuarioId, FiltroDoCatalogo filtro,
        int pagina, int tamanho, CancellationToken ct = default)
    {
        var biblioteca = await bibliotecas.ObterAsync(usuarioId, ct);
        var semOsAdquiridos = filtro with { IgnorarIds = biblioteca.Itens.Select(i => i.JogoId).ToList() };

        return await catalogo.ConsultarAsync(semOsAdquiridos, pagina, tamanho, ct);
    }
}
