using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TheThroneOfGames.Domain.Bibliotecas;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Infrastructure.Persistence;

internal static class Gravacao
{
    /// <summary>
    /// Grava e traduz a violação de índice único. Duas requisições simultâneas passam pela
    /// checagem da aplicação, e quem decide é o banco.
    /// </summary>
    public static async Task GravarAsync(this DbContext context, string mensagemDeDuplicidade, CancellationToken ct)
    {
        try
        {
            await context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new ConcurrencyConflictException(mensagemDeDuplicidade, ex);
        }
    }

    public static void MarcarParaAtualizacao(this DbContext context, object entidade)
    {
        if (context.Entry(entidade).State == EntityState.Detached)
            context.Update(entidade);
    }
}

public sealed class UsuarioRepository(MainDbContext context) : IUsuarioRepository
{
    public Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        context.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<Usuario?> ObterPorEmailAsync(Email email, CancellationToken ct = default) =>
        context.Usuarios.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<Usuario?> ObterPorTokenDeAtivacaoAsync(string token, CancellationToken ct = default) =>
        string.IsNullOrWhiteSpace(token)
            ? Task.FromResult<Usuario?>(null)
            : context.Usuarios.FirstOrDefaultAsync(u => u.TokenDeAtivacao == token, ct);

    public async Task<IReadOnlyList<Usuario>> ListarAsync(CancellationToken ct = default) =>
        await context.Usuarios.OrderBy(u => u.Nome).ToListAsync(ct);

    public Task AdicionarAsync(Usuario usuario, CancellationToken ct = default)
    {
        context.Usuarios.Add(usuario);
        return context.GravarAsync(Usuario.EmailEmUso.Message, ct);
    }

    public Task AtualizarAsync(Usuario usuario, CancellationToken ct = default)
    {
        context.MarcarParaAtualizacao(usuario);
        return context.GravarAsync(Usuario.EmailEmUso.Message, ct);
    }
}

public sealed class JogoRepository(MainDbContext context) : IJogoRepository
{
    public Task<Jogo?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        context.Jogos.FirstOrDefaultAsync(j => j.Id == id, ct);

    public async Task<IReadOnlyList<Jogo>> ObterPorIdsAsync(IReadOnlyCollection<Guid> ids,
        CancellationToken ct = default) =>
        await context.Jogos.Where(j => ids.Contains(j.Id)).ToListAsync(ct);

    public Task<bool> ExisteOutroComNomeAsync(string nome, Guid ignorarId, CancellationToken ct = default)
    {
        var procurado = nome.ToLower();
        return context.Jogos.AnyAsync(j => j.Id != ignorarId && j.Nome.ToLower() == procurado, ct);
    }

    public async Task<IReadOnlyList<Jogo>> ListarAsync(CancellationToken ct = default) =>
        await context.Jogos.OrderBy(j => j.Nome).ToListAsync(ct);

    public async Task<Pagina<Jogo>> BuscarDisponiveisAsync(FiltroDoCatalogo filtro, Paginacao paginacao,
        CancellationToken ct = default)
    {
        var consulta = context.Jogos.AsNoTracking().Where(j => j.Disponivel);

        if (Procurado(filtro.Busca) is { } busca)
            consulta = consulta.Where(j => j.Nome.ToLower().Contains(busca));
        if (Procurado(filtro.Genero) is { } genero)
            consulta = consulta.Where(j => j.Genero.ToLower() == genero);
        if (Procurado(filtro.Fornecedor) is { } fornecedor)
            consulta = consulta.Where(j => j.Fornecedor != null && j.Fornecedor.ToLower() == fornecedor);
        if (filtro.IgnorarIds is { Count: > 0 } ignorados)
            consulta = consulta.Where(j => !ignorados.Contains(j.Id));

        var total = await consulta.CountAsync(ct);
        var itens = await consulta
            .OrderBy(j => j.Nome)
            .Skip(paginacao.Anteriores)
            .Take(paginacao.Tamanho)
            .ToListAsync(ct);

        return new Pagina<Jogo>(itens, paginacao, total);
    }

    private static string? Procurado(string? texto)
    {
        var aparado = Texto.Aparar(texto);
        return aparado.Length == 0 ? null : aparado.ToLower();
    }

    public Task AdicionarAsync(Jogo jogo, CancellationToken ct = default)
    {
        context.Jogos.Add(jogo);
        return context.GravarAsync(Jogo.NomeEmUso.Message, ct);
    }

    public Task AtualizarAsync(Jogo jogo, CancellationToken ct = default)
    {
        context.MarcarParaAtualizacao(jogo);
        return context.GravarAsync(Jogo.NomeEmUso.Message, ct);
    }
}

public sealed class PromocaoRepository(MainDbContext context) : IPromocaoRepository
{
    public Task<Promocao?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        context.Promocoes.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Promocao>> ListarAsync(CancellationToken ct = default) =>
        await context.Promocoes.OrderByDescending(p => p.InicioEm).ToListAsync(ct);

    public async Task<IReadOnlyList<Promocao>> ListarVigentesAsync(DateTimeOffset instante,
        CancellationToken ct = default)
    {
        var emUtc = instante.ToUniversalTime();
        return await context.Promocoes
            .Where(p => p.EncerradaEm == null && p.InicioEm <= emUtc && p.FimEm > emUtc)
            .ToListAsync(ct);
    }

    public async Task AdicionarAsync(Promocao promocao, CancellationToken ct = default)
    {
        context.Promocoes.Add(promocao);
        await context.SaveChangesAsync(ct);
    }

    public async Task AtualizarAsync(Promocao promocao, CancellationToken ct = default)
    {
        context.MarcarParaAtualizacao(promocao);
        await context.SaveChangesAsync(ct);
    }
}

public sealed class BibliotecaRepository(MainDbContext context) : IBibliotecaRepository
{
    public async Task<Biblioteca> ObterAsync(Guid usuarioId, CancellationToken ct = default)
    {
        var itens = await context.ItensDaBiblioteca
            .Where(i => i.UsuarioId == usuarioId)
            .OrderBy(i => i.AdquiridoEm)
            .ToListAsync(ct);
        return Biblioteca.Carregar(usuarioId, itens);
    }

    public Task SalvarAsync(Biblioteca biblioteca, CancellationToken ct = default)
    {
        context.ItensDaBiblioteca.AddRange(
            biblioteca.ItensNovos.Where(item => context.Entry(item).State == EntityState.Detached));
        return context.GravarAsync(Biblioteca.JogoJaAdquirido.Message, ct);
    }
}
