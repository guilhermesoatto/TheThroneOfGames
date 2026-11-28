using Dapper;
using Microsoft.EntityFrameworkCore;
using TheThroneOfGames.Application.Bibliotecas;

namespace TheThroneOfGames.Infrastructure.Persistence;

/// <summary>A consulta em EF Core: um JOIN que traz só as colunas usadas.</summary>
public sealed class ConsultaDaBibliotecaEf(MainDbContext context) : IConsultaDaBiblioteca
{
    public async Task<IReadOnlyList<ItemDaBibliotecaLido>> ListarAsync(Guid usuarioId, CancellationToken ct = default)
    {
        var linhas = await (
                from item in context.ItensDaBiblioteca
                join jogo in context.Jogos on item.JogoId equals jogo.Id
                where item.UsuarioId == usuarioId
                orderby item.AdquiridoEm, item.JogoId
                select new
                {
                    item.JogoId,
                    jogo.Nome,
                    jogo.Genero,
                    jogo.Fornecedor,
                    item.PrecoPago,
                    item.PromocaoId,
                    item.AdquiridoEm,
                    jogo.Disponivel
                })
            .ToListAsync(ct);

        return linhas
            .Select(l => new ItemDaBibliotecaLido(l.JogoId, l.Nome, l.Genero, l.Fornecedor, l.PrecoPago.Valor,
                l.PromocaoId, l.AdquiridoEm, l.Disponivel))
            .ToList();
    }
}

/// <summary>A mesma consulta com Dapper e SQL escrito à mão. Funciona somente com SQL Server.</summary>
public sealed class ConsultaDaBibliotecaDapper(MainDbContext context) : IConsultaDaBiblioteca
{
    // Os nomes das colunas devem acompanhar o mapeamento do EF; o teste de integração cobra isso.
    private const string Sql = """
        SELECT i.JogoId, j.Nome, j.Genero, j.Fornecedor, i.PrecoPago, i.PromocaoId, i.AdquiridoEm, j.Disponivel
        FROM ItensDaBiblioteca AS i
        INNER JOIN Jogos AS j ON j.Id = i.JogoId
        WHERE i.UsuarioId = @usuarioId
        ORDER BY i.AdquiridoEm, i.JogoId
        """;

    public async Task<IReadOnlyList<ItemDaBibliotecaLido>> ListarAsync(Guid usuarioId, CancellationToken ct = default)
    {
        // Usa a conexão do contexto: o Dapper abre e fecha quando ela está fechada.
        var linhas = await context.Database.GetDbConnection().QueryAsync<ItemDaBibliotecaLido>(
            new CommandDefinition(Sql, new { usuarioId }, cancellationToken: ct));

        return linhas.AsList();
    }
}
