using Microsoft.EntityFrameworkCore;

namespace Drydock.Data.Database;

/// <summary>
/// La base de datos local de Drydock (SQLite, en <c>%LocalAppData%\Drydock\drydock.db</c>).
/// Guarda lo que tiene que sobrevivir a cerrar la app: la cola de actualizaciones y las reglas del usuario.
/// </summary>
public sealed class DrydockDbContext(DbContextOptions<DrydockDbContext> options) : DbContext(options)
{
    public DbSet<QueueItemEntity> QueueItems => Set<QueueItemEntity>();

    public DbSet<UpdateRuleEntity> UpdateRules => Set<UpdateRuleEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<QueueItemEntity>(entity =>
        {
            entity.ToTable("QueueItems");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.PackageId).IsRequired();
            entity.Property(item => item.CatalogName).IsRequired();
            entity.Property(item => item.Name).IsRequired();
            entity.Property(item => item.State).HasConversion<string>(); // Como texto: se lee mejor y no depende del orden del enum
            entity.HasIndex(item => item.Position);
        });

        modelBuilder.Entity<UpdateRuleEntity>(entity =>
        {
            entity.ToTable("UpdateRules");
            entity.HasKey(rule => rule.PackageId);
            entity.Property(rule => rule.PackageId).UseCollation("NOCASE"); // Los Id de WinGet no distinguen mayúsculas
            entity.Property(rule => rule.PackageName).IsRequired();
            entity.Property(rule => rule.Kind).HasConversion<string>();
        });
    }
}
