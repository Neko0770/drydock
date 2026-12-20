namespace Drydock.Core.SafePoints;

/// <summary>Cómo ha ido pedir a Windows un punto de restauración.</summary>
/// <param name="Created">Windows lo ha aceptado (puede no crearlo si ya hay uno de las últimas 24 horas).</param>
/// <param name="Cancelled">El usuario dijo que no al UAC.</param>
public sealed record RestorePointResult(bool Created, bool Cancelled = false, string? Error = null);

/// <summary>Pide a Windows un punto de restauración (necesita administrador: lo hace el helper elevado).</summary>
public interface IRestorePointCreator
{
    Task<RestorePointResult> CreateAsync(string description, CancellationToken cancellationToken = default);
}

/// <summary>Las reglas del punto de restauración de Windows.</summary>
public static class RestorePointRules
{
    /// <summary>Windows corta la descripción; se deja corta y sin caracteres raros.</summary>
    public const int MaxDescriptionLength = 64;

    /// <summary>
    /// Deja la descripción solo con letras, números, espacios y <c>. , : - ( )</c>.
    /// El helper elevado la vuelve a limpiar: lo que llega por la tubería nunca se usa tal cual con permisos de administrador.
    /// </summary>
    public static string CleanDescription(string? description)
    {
        var clean = new string((description ?? string.Empty)
            .Where(character => char.IsLetterOrDigit(character) || character is ' ' or '.' or ',' or ':' or '-' or '(' or ')')
            .ToArray()).Trim();
        if (clean.Length == 0)
        {
            clean = "Drydock";
        }

        return clean.Length > MaxDescriptionLength ? clean[..MaxDescriptionLength].TrimEnd() : clean;
    }
}
