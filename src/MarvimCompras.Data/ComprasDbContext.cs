using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MarvimCompras.Data;

public class ComprasDbContext(DbContextOptions<ComprasDbContext> options) : DbContext(options)
{
    public DbSet<ListaDeCompras> Listas => Set<ListaDeCompras>();

    public DbSet<Item> Itens => Set<Item>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<ListaDeCompras>(lista =>
        {
            lista.Property(l => l.Nome).HasMaxLength(32);
            lista.HasIndex(l => l.Nome).IsUnique();
            lista.HasMany(l => l.Itens)
                .WithOne(i => i.Lista)
                .HasForeignKey(i => i.ListaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Item>(item =>
        {
            item.Property(i => i.Estado).HasConversion<string>().HasMaxLength(16);
            // Um Item repetido só é barrado entre os pendentes: depois de comprado, pode voltar à lista.
            item.HasIndex(i => new { i.ListaId, i.TextoNormalizado })
                .IsUnique()
                .HasFilter("\"Estado\" = 'Pendente'");
        });
    }
}

/// <summary>Usado só pelo `dotnet ef` para gerar migrations; não abre conexão.</summary>
public class ComprasDbContextFactory : IDesignTimeDbContextFactory<ComprasDbContext>
{
    public ComprasDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ComprasDbContext>()
            .UseNpgsql("Host=localhost;Database=marvim_compras")
            .Options);
}
