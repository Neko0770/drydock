using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Drydock.Data.Database;

/// <summary>Abre la base de datos y la pone al día con las migraciones.</summary>
public static class DrydockDatabase
{
    /// <summary>El archivo de siempre, junto a <c>settings.json</c>.</summary>
    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Drydock",
        "drydock.db");

    public static DbContextOptions<DrydockDbContext> CreateOptions(string filePath) =>
        new DbContextOptionsBuilder<DrydockDbContext>()
            .UseSqlite($"Data Source={filePath}")
            .Options;

    /// <summary>
    /// Crea la carpeta si hace falta y aplica las migraciones que falten (la primera vez, crea las tablas).
    /// Devuelve la fábrica de contextos para los almacenes.
    /// </summary>
    public static Func<DrydockDbContext> Open(string filePath)
    {
        var folder = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        var options = CreateOptions(filePath);
        using (var context = new DrydockDbContext(options))
        {
            if (!context.Database.GetMigrations().Any())
            {
                // Las migraciones se generan con dotnet ef (ver docs/PLAN.md, F2-05): sin ellas no hay tablas
                throw new InvalidOperationException(
                    "Drydock.Data no tiene migraciones. Genera la inicial con: dotnet ef migrations add Inicial --project src/Drydock.Data --startup-project src/Drydock.Data --output-dir Database/Migrations");
            }

            context.Database.Migrate();
        }

        return () => new DrydockDbContext(options);
    }
}

/// <summary>Lo usa <c>dotnet ef</c> para crear migraciones sin arrancar la app.</summary>
internal sealed class DrydockDbContextDesignFactory : IDesignTimeDbContextFactory<DrydockDbContext>
{
    public DrydockDbContext CreateDbContext(string[] args) => new(DrydockDatabase.CreateOptions(DrydockDatabase.DefaultPath));
}
