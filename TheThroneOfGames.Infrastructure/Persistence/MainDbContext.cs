using Microsoft.EntityFrameworkCore;
using TheThroneOfGames.Domain.Bibliotecas;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Infrastructure.Persistence;

public class MainDbContext(DbContextOptions<MainDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Jogo> Jogos => Set<Jogo>();
    public DbSet<Promocao> Promocoes => Set<Promocao>();
    public DbSet<ItemDaBiblioteca> ItensDaBiblioteca => Set<ItemDaBiblioteca>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Eventos de domínio não são persistidos junto com o agregado.
        modelBuilder.Ignore<DomainEvent>();
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MainDbContext).Assembly);
    }
}
