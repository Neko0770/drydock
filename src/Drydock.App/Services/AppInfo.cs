using System.Reflection;

namespace Drydock.App.Services;

/// <summary>La versión de Drydock y de Windows (para Ajustes, el panel y los comentarios).</summary>
public static class AppInfo
{
    /// <summary>La versión de Drydock, por ejemplo <c>0.1.0</c> (la pone el workflow de release a partir de la etiqueta).</summary>
    public static string Version { get; } = ReadVersion();

    /// <summary>Windows 10 u 11 con su número de compilación, sin nada que identifique al PC.</summary>
    public static string WindowsVersion
    {
        get
        {
            var version = Environment.OSVersion.Version;
            var name = version.Major == 10 && version.Build >= 22000 ? "Windows 11" : $"Windows {version.Major}";
            return $"{name} ({version.Major}.{version.Minor}.{version.Build})";
        }
    }

    private static string ReadVersion()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            // Quita lo que añade .NET después del «+» (el commit)
            var plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus > 0 ? informational[..plus] : informational;
        }

        return assembly.GetName().Version?.ToString(3) ?? "0.0.0";
    }
}
