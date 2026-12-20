using Drydock.Core.Actions;
using Drydock.Core.Apps;

namespace Drydock.Core.Icons;

/// <summary>De qué archivo se saca el icono de una app y qué icono de dentro (los .exe y .dll pueden tener varios).</summary>
public sealed record IconLocation(string Path, int Index);

/// <summary>Decide de dónde sacar el icono de una app del registro.</summary>
public static class IconLocator
{
    private static readonly string[] IconFiles = [".exe", ".ico", ".dll"];

    /// <summary>
    /// Primero el <c>DisplayIcon</c> que declara la app (por ejemplo <c>"C:\App\app.exe",0</c>);
    /// si no sirve, el mismo ejecutable que se usa para abrirla. <c>null</c> si no hay de dónde sacarlo.
    /// </summary>
    public static IconLocation? Locate(InstalledApp app, IFileProbe files)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(files);

        if (Parse(app.DisplayIcon) is { } declared && files.FileExists(declared.Path))
        {
            return declared;
        }

        return LaunchTargetResolver.Resolve(app, files) is { Kind: LaunchTargetKind.Executable } target
            ? new IconLocation(target.Value, 0)
            : null;
    }

    /// <summary>Lee un <c>DisplayIcon</c>: quita comillas, separa el «,índice» y solo acepta .exe, .ico y .dll.</summary>
    public static IconLocation? Parse(string? displayIcon)
    {
        if (string.IsNullOrWhiteSpace(displayIcon))
        {
            return null;
        }

        var text = displayIcon.Trim();
        var index = 0;
        var comma = text.LastIndexOf(',');
        if (comma > 0 && int.TryParse(text[(comma + 1)..].Trim(), out var parsed))
        {
            index = parsed;
            text = text[..comma].Trim();
        }

        text = text.Trim('"').Trim();
        var extension = System.IO.Path.GetExtension(text);
        return text.Length > 0 && IconFiles.Contains(extension, StringComparer.OrdinalIgnoreCase)
            ? new IconLocation(Environment.ExpandEnvironmentVariables(text), index)
            : null;
    }
}

/// <summary>Saca el icono de una app como imagen PNG.</summary>
public interface IAppIconProvider
{
    /// <summary>El icono en PNG de unos <paramref name="size"/> píxeles, o <c>null</c> si la app no tiene.</summary>
    Task<byte[]?> GetIconPngAsync(InstalledApp app, int size, CancellationToken cancellationToken = default);
}
