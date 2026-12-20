using System.Runtime.InteropServices;
using Drydock.Core.Apps;
using Drydock.Core.Inventory;
using Windows.ApplicationModel;
using Windows.Management.Deployment;
using Windows.System;

namespace Drydock.Windows.Inventory;

/// <summary>
/// Lee las apps MSIX del usuario actual (las de la Microsoft Store y otras empaquetadas).
/// Solo lee los datos de cada paquete; qué es una app lo decide <see cref="MsixPackageParser"/> en Core.
/// </summary>
public sealed class MsixAppSource : IAppSource
{
    public string Name => "Microsoft Store (MSIX)";

    public Task<IReadOnlyList<InstalledApp>> GetInstalledAppsAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => ReadAll(cancellationToken), cancellationToken);

    private static IReadOnlyList<InstalledApp> ReadAll(CancellationToken cancellationToken)
    {
        var manager = new PackageManager();
        var apps = new List<InstalledApp>();

        // Una cadena vacía significa "el usuario actual": no hace falta ser administrador
        foreach (var package in manager.FindPackagesForUser(string.Empty))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (TryRead(package) is { } info && MsixPackageParser.Parse(info) is { } app)
            {
                apps.Add(app);
            }
        }

        return apps;
    }

    private static MsixPackageInfo? TryRead(Package package)
    {
        try
        {
            var id = package.Id;
            var version = id.Version;
            var isDependency = package.IsFramework || package.IsResourcePackage;

            return new MsixPackageInfo
            {
                FullName = id.FullName,
                FamilyName = id.FamilyName,
                IdentityName = id.Name,
                DisplayName = package.DisplayName,
                PublisherDisplayName = package.PublisherDisplayName,
                Version = $"{version.Major}.{version.Minor}.{version.Build}.{version.Revision}",
                InstalledPath = package.InstalledPath,
                InstalledDate = package.InstalledDate,
                Architecture = ToAppArchitecture(id.Architecture),
                IsFramework = package.IsFramework,
                IsResourcePackage = package.IsResourcePackage,
                IsSystem = package.SignatureKind == PackageSignatureKind.System,
                // Las dependencias no tienen nada que abrir: ni se pregunta (ahorra tiempo)
                AppEntries = isDependency ? [] : ReadAppEntries(package),
            };
        }
        catch (Exception exception) when (exception is COMException or FileNotFoundException or UnauthorizedAccessException or ArgumentException)
        {
            return null; // Un paquete roto o a medio instalar no debe impedir leer los demás
        }
    }

    private static List<MsixAppEntry> ReadAppEntries(Package package) =>
        package.GetAppListEntries()
            .Select(entry => new MsixAppEntry(entry.AppUserModelId, entry.DisplayInfo.DisplayName))
            .ToList();

    private static AppArchitecture ToAppArchitecture(ProcessorArchitecture architecture) => architecture switch
    {
        ProcessorArchitecture.X86 => AppArchitecture.X86,
        ProcessorArchitecture.X64 => AppArchitecture.X64,
        ProcessorArchitecture.Arm64 => AppArchitecture.Arm64,
        ProcessorArchitecture.Neutral => AppArchitecture.Neutral,
        _ => AppArchitecture.Unknown,
    };
}
