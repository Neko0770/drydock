namespace Drydock.Core.Apps;

/// <summary>Abre un enlace con el programa que Windows tenga para él (navegador, Microsoft Store…).</summary>
public interface ILinkOpener
{
    /// <summary>Abre el enlace si <see cref="LinkPolicy.IsSafe"/> lo permite. Devuelve <c>false</c> si no se abrió.</summary>
    bool Open(string uri);
}

/// <summary>
/// Qué enlaces se pueden abrir. Las notas de versión vienen de manifiestos de terceros: solo se abren
/// páginas web y la Microsoft Store, nunca archivos ni programas del PC.
/// </summary>
public static class LinkPolicy
{
    public static bool IsSafe(string? uri) =>
        Uri.TryCreate(uri?.Trim(), UriKind.Absolute, out var parsed)
        && (parsed.Scheme == Uri.UriSchemeHttps || parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == "ms-windows-store");
}
