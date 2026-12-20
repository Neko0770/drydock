namespace Drydock.Core.Apps;

/// <summary>Una fuente de apps instaladas: el registro, los paquetes MSIX…</summary>
public interface IAppSource
{
    /// <summary>Nombre corto de la fuente, para los mensajes de error.</summary>
    string Name { get; }

    /// <summary>Lee todas las apps de esta fuente.</summary>
    Task<IReadOnlyList<InstalledApp>> GetInstalledAppsAsync(CancellationToken cancellationToken = default);
}
