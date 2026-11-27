using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheThroneOfGames.Domain.Bibliotecas;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Identidade;

namespace TheThroneOfGames.Infrastructure.Persistence;

// Os IDs são gerados pelo domínio. Os Value Objects viram colunas simples por conversão.

internal sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).ValueGeneratedNever();
        builder.Property(u => u.Nome).IsRequired().HasMaxLength(Usuario.TamanhoMaximoDoNome);
        builder.Property(u => u.Email)
            .HasConversion(email => email.Valor, valor => Email.Restaurar(valor))
            .IsRequired()
            .HasMaxLength(Email.TamanhoMaximo);
        builder.HasIndex(u => u.Email).IsUnique();
        builder.Property(u => u.SenhaHash).IsRequired();
        builder.Property(u => u.Perfil)
            .HasConversion(perfil => perfil.NomeDoPapel(), valor => PerfisDeAcesso.Restaurar(valor))
            .IsRequired();
        builder.Property(u => u.Ativo);
        builder.Property(u => u.TokenDeAtivacao);
    }
}

internal sealed class JogoConfiguration : IEntityTypeConfiguration<Jogo>
{
    public void Configure(EntityTypeBuilder<Jogo> builder)
    {
        builder.ToTable("Jogos");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).ValueGeneratedNever();
        builder.Property(j => j.Nome).IsRequired().HasMaxLength(Jogo.TamanhoMaximoDoNome);
        builder.HasIndex(j => j.Nome).IsUnique();
        builder.Property(j => j.Genero).IsRequired().HasMaxLength(Jogo.TamanhoMaximoDoGenero);
        builder.Property(j => j.Fornecedor).HasMaxLength(Jogo.TamanhoMaximoDoFornecedor);
        builder.Property(j => j.Descricao);
        builder.Property(j => j.Preco)
            .HasConversion(preco => preco.Valor, valor => Preco.Restaurar(valor))
            .IsRequired()
            .HasPrecision(18, 2);
        builder.Property(j => j.Disponivel);
        builder.Property(j => j.CriadoEm);
        builder.Property(j => j.AtualizadoEm);
    }
}

internal sealed class PromocaoConfiguration : IEntityTypeConfiguration<Promocao>
{
    public void Configure(EntityTypeBuilder<Promocao> builder)
    {
        builder.ToTable("Promocoes");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Titulo).IsRequired().HasMaxLength(Promocao.TamanhoMaximoDoTitulo);
        builder.Property(p => p.Descricao);
        builder.Property(p => p.Desconto)
            .HasConversion(desconto => desconto.Percentual, valor => Desconto.Restaurar(valor))
            .IsRequired();
        builder.Property(p => p.InicioEm);
        builder.Property(p => p.FimEm);
        builder.Property(p => p.EncerradaEm);
        // Listas privadas do agregado, guardadas como JSON.
        builder.PrimitiveCollection<List<string>>("Categorias").IsRequired();
        builder.PrimitiveCollection<List<string>>("Fornecedores").IsRequired();
        builder.PrimitiveCollection<List<Guid>>("JogoIds").IsRequired();
    }
}

internal sealed class ItemDaBibliotecaConfiguration : IEntityTypeConfiguration<ItemDaBiblioteca>
{
    public void Configure(EntityTypeBuilder<ItemDaBiblioteca> builder)
    {
        builder.ToTable("ItensDaBiblioteca");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.UsuarioId);
        builder.Property(i => i.JogoId);
        builder.Property(i => i.PrecoPago)
            .HasConversion(preco => preco.Valor, valor => Preco.Restaurar(valor))
            .IsRequired()
            .HasPrecision(18, 2);
        builder.Property(i => i.PromocaoId);
        builder.Property(i => i.AdquiridoEm);

        // Um usuário não tem o mesmo jogo duas vezes (R4), mesmo com requisições simultâneas.
        builder.HasIndex(i => new { i.UsuarioId, i.JogoId }).IsUnique();

        // O banco recusa apagar quem tem itens: usuários são desativados (R11) e jogos,
        // indisponibilizados (R5).
        builder.HasOne<Usuario>().WithMany().HasForeignKey(i => i.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Jogo>().WithMany().HasForeignKey(i => i.JogoId).OnDelete(DeleteBehavior.Restrict);
    }
}
