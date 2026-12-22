namespace Drydock.Core.Apps;

/// <summary>
/// Qué página se abre con «Web» (la página de descarga de la app): la de la Microsoft Store si es una app MSIX;
/// si no, la que declara la propia app en el registro; y si no declara ninguna, una búsqueda de su nombre.
/// Solo se devuelven páginas web o de la Store (<see cref="LinkPolicy"/>), nunca archivos del PC.
/// </summary>
public static class AppLinks
{
    private const string MsixIdPrefix = "msix:";

    /// <summary>La página de descarga de la app.</summary>
    public static string DownloadPage(InstalledApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return OwnPage(app) ?? SearchPage(app.Name);
    }

    /// <summary>La página que declara la app (o la de la Store), o <c>null</c> si no tiene.</summary>
    public static string? OwnPage(InstalledApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (app.Source == AppSource.Msix && app.Id.StartsWith(MsixIdPrefix, StringComparison.Ordinal) && app.Id.Length > MsixIdPrefix.Length)
        {
            return $"ms-windows-store://pdp/?PFN={Uri.EscapeDataString(app.Id[MsixIdPrefix.Length..])}";
        }

        // Primero la de actualizaciones (suele ser la de descargas), luego la web de la app y la de ayuda
        return new[] { app.UpdateInfoUrl, app.AboutUrl, app.HelpUrl }.Select(Normalize).FirstOrDefault(url => url is not null);
    }

    /// <summary>Una búsqueda web de «<paramref name="name"/> download».</summary>
    public static string SearchPage(string name) =>
        "https://www.bing.com/search?q=" + Uri.EscapeDataString($"{name.Trim()} download");

    /// <summary>
    /// Deja una dirección del registro lista para abrir: acepta las que no llevan <c>https://</c>
    /// (por ejemplo <c>www.7-zip.org</c>) y descarta todo lo que no sea una página web.
    /// </summary>
    public static string? Normalize(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var text = url.Trim();
        if (!text.Contains("://", StringComparison.Ordinal))
        {
            // Sin esquema: solo si parece un dominio (nada de rutas de Windows ni texto suelto)
            if (text.Contains(' ', StringComparison.Ordinal) || text.Contains('\\', StringComparison.Ordinal) || !text.Contains('.', StringComparison.Ordinal) || text.Contains(':', StringComparison.Ordinal))
            {
                return null;
            }

            text = "https://" + text;
        }

        return Uri.TryCreate(text, UriKind.Absolute, out var parsed)
            && (parsed.Scheme == Uri.UriSchemeHttps || parsed.Scheme == Uri.UriSchemeHttp)
            && !string.IsNullOrEmpty(parsed.Host)
            ? parsed.AbsoluteUri
            : null;
    }
}
