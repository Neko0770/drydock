using Drydock.Core.Leftovers;

namespace Drydock.Windows.Leftovers;

/// <summary>Lee de Windows dónde están las carpetas importantes en este PC.</summary>
public static class WindowsKnownFolders
{
    public static KnownFolders Read()
    {
        static string Folder(Environment.SpecialFolder folder) => Environment.GetFolderPath(folder);
        var profile = Folder(Environment.SpecialFolder.UserProfile);

        return new KnownFolders
        {
            Windows = Folder(Environment.SpecialFolder.Windows),
            ProgramFiles = Folder(Environment.SpecialFolder.ProgramFiles),
            ProgramFilesX86 = Folder(Environment.SpecialFolder.ProgramFilesX86),
            ProgramData = Folder(Environment.SpecialFolder.CommonApplicationData),
            UserProfile = profile,
            AppDataRoaming = Folder(Environment.SpecialFolder.ApplicationData),
            AppDataLocal = Folder(Environment.SpecialFolder.LocalApplicationData),
            UserLibraries =
            [
                Folder(Environment.SpecialFolder.MyDocuments),
                Folder(Environment.SpecialFolder.DesktopDirectory),
                Folder(Environment.SpecialFolder.MyMusic),
                Folder(Environment.SpecialFolder.MyPictures),
                Folder(Environment.SpecialFolder.MyVideos),
                Path.Combine(profile, "Downloads"),
            ],
        };
    }
}
