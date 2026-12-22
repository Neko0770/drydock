using System.Security;
using Drydock.Core.LastUse;
using Microsoft.Win32;

namespace Drydock.Windows.LastUse;

/// <summary>
/// Lee UserAssist (<c>HKCU\...\Explorer\UserAssist</c>): lo que el Explorador apunta cada vez que abres algo desde el menú Inicio,
/// el escritorio o la barra de tareas. Los nombres están en ROT13 y la fecha de la última vez va en los bytes 60-67 (FILETIME).
/// No necesita administrador, pero no ve lo que se abre de otras formas (por ejemplo, desde otra app).
/// </summary>
public static class UserAssistReader
{
    private const string Root = @"Software\Microsoft\Windows\CurrentVersion\Explorer\UserAssist";
    private const int LastRunOffset = 60;

    // Algunos nombres empiezan por el GUID de una carpeta conocida en vez de por la ruta
    private static readonly Dictionary<string, Environment.SpecialFolder> KnownFolderIds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["{6D809377-6AF0-444B-8957-A3773F02200E}"] = Environment.SpecialFolder.ProgramFiles,      // ProgramFilesX64
        ["{905E63B6-C1BF-494E-B29C-65B732D3D21A}"] = Environment.SpecialFolder.ProgramFiles,      // ProgramFiles
        ["{7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E}"] = Environment.SpecialFolder.ProgramFilesX86,   // ProgramFilesX86
        ["{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}"] = Environment.SpecialFolder.System,
        ["{D65231B0-B2F1-4857-A4CE-A8E7C6EA7D27}"] = Environment.SpecialFolder.SystemX86,
        ["{F38BF404-1D43-42F2-9305-67DE0B28FC23}"] = Environment.SpecialFolder.Windows,
        ["{F1B32785-6FBA-4FCF-9D55-7B8E7F157091}"] = Environment.SpecialFolder.LocalApplicationData,
        ["{3EB685DB-65F9-4CF6-A03A-E3EF65729F3D}"] = Environment.SpecialFolder.ApplicationData,
        ["{62AB5D82-FDC1-4DC3-A9DD-070D1D495D97}"] = Environment.SpecialFolder.CommonApplicationData,
        ["{5E6C858F-0E22-4760-9AFE-EA3317B67173}"] = Environment.SpecialFolder.UserProfile,
    };

    public static IReadOnlyList<LastUseSignal> Read()
    {
        var signals = new List<LastUseSignal>();
        try
        {
            using var root = Registry.CurrentUser.OpenSubKey(Root);
            if (root is null)
            {
                return signals;
            }

            foreach (var guid in root.GetSubKeyNames())
            {
                using var count = root.OpenSubKey($@"{guid}\Count");
                if (count is null)
                {
                    continue;
                }

                foreach (var name in count.GetValueNames())
                {
                    if (count.GetValue(name) is byte[] { Length: >= LastRunOffset + 8 } data
                        && ToSignal(Rot13(name), BitConverter.ToInt64(data, LastRunOffset)) is { } signal)
                    {
                        signals.Add(signal);
                    }
                }
            }
        }
        catch (Exception exception) when (exception is SecurityException or UnauthorizedAccessException or IOException)
        {
            // Sin permiso o roto: se sigue con las demás fuentes
        }

        return signals;
    }

    internal static LastUseSignal? ToSignal(string name, long fileTime)
    {
        if (fileTime <= 0 || name.StartsWith("UEME_", StringComparison.OrdinalIgnoreCase))
        {
            return null; // Entradas de control de UserAssist, no programas
        }

        DateTimeOffset when;
        try
        {
            when = new DateTimeOffset(DateTime.FromFileTimeUtc(fileTime), TimeSpan.Zero);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }

        var path = ExpandKnownFolder(name);
        if (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && path.Contains('\\', StringComparison.Ordinal))
        {
            return new LastUseSignal(LastUseSource.UserAssist, LastUseKeyKind.ExecutablePath, path, when);
        }

        // Las apps MSIX aparecen por su AUMID: «Familia_xxxx!App»
        if (name.Contains('!', StringComparison.Ordinal) && !name.Contains('\\', StringComparison.Ordinal))
        {
            return new LastUseSignal(LastUseSource.UserAssist, LastUseKeyKind.AppUserModelId, name, when);
        }

        return null; // Accesos directos (.lnk) y otras cosas: no dicen de qué app son
    }

    internal static string Rot13(string text) => string.Create(text.Length, text, (span, source) =>
    {
        for (var i = 0; i < source.Length; i++)
        {
            var c = source[i];
            span[i] = c switch
            {
                >= 'a' and <= 'z' => (char)('a' + ((c - 'a' + 13) % 26)),
                >= 'A' and <= 'Z' => (char)('A' + ((c - 'A' + 13) % 26)),
                _ => c,
            };
        }
    });

    private static string ExpandKnownFolder(string name)
    {
        var end = name.StartsWith('{') ? name.IndexOf('}', StringComparison.Ordinal) : -1;
        if (end < 0)
        {
            return name;
        }

        var id = name[..(end + 1)];
        return KnownFolderIds.TryGetValue(id, out var folder) && Environment.GetFolderPath(folder) is { Length: > 0 } path
            ? path + name[(end + 1)..]
            : name;
    }
}
