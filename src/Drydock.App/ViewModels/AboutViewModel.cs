using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drydock.App.Localization;
using Drydock.App.Services;
using Drydock.Core.About;
using Drydock.Core.Apps;
using Drydock.Core.Settings;

namespace Drydock.App.ViewModels;

/// <summary>
/// «Acerca de Drydock»: la versión, las Novedades (notas de cada versión, que van dentro de la app),
/// enviar comentarios (issues de GitHub) y los enlaces a la licencia, las de terceros y la privacidad.
/// </summary>
public sealed partial class AboutViewModel : ViewModelBase
{
    private const string NotesResourcePrefix = "ReleaseNotes.";

    private readonly ILinkOpener _links;
    private readonly ISettingsStore _settings;

    public AboutViewModel(Localizer localizer, ILinkOpener links, ISettingsStore settings)
    {
        Loc = localizer;
        _links = links;
        _settings = settings;
        Releases = LoadReleaseNotes();
    }

    public Localizer Loc { get; }

    /// <summary>«v0.1.0», para el panel de la izquierda.</summary>
    public string ShortVersion => $"v{AppInfo.Version}";

    public string VersionText => Loc.Format(Loc.SelfUpdateVersionFormat, AppInfo.Version);

    /// <summary>Las notas de todas las versiones, de la más nueva a la más vieja.</summary>
    public IReadOnlyList<ReleaseNotesViewModel> Releases { get; }

    public bool HasReleases => Releases.Count > 0;

    /// <summary>Se ve la ventanita de «Novedades».</summary>
    [ObservableProperty]
    public partial bool IsWhatsNewOpen { get; set; }

    /// <summary>
    /// Al arrancar: si Drydock se ha actualizado desde la última vez, enseña las Novedades.
    /// Siempre apunta la versión actual (la primera vez no las enseña: sale el tutorial).
    /// </summary>
    public void CheckAfterUpdate()
    {
        try
        {
            var saved = _settings.Load();
            if (ReleaseNotes.ShouldShowAfterUpdate(saved.LastSeenVersion, AppInfo.Version) && HasReleases)
            {
                IsWhatsNewOpen = true;
            }

            if (saved.LastSeenVersion != AppInfo.Version)
            {
                _settings.Save(saved with { LastSeenVersion = AppInfo.Version });
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Sin ajustes no pasa nada: no salen las Novedades
        }
    }

    [RelayCommand]
    private void ShowWhatsNew() => IsWhatsNewOpen = true;

    [RelayCommand]
    private void CloseWhatsNew() => IsWhatsNewOpen = false;

    [RelayCommand]
    private void ReportBug() => _links.Open(FeedbackLinks.NewIssue(FeedbackKind.Bug, AppInfo.Version, AppInfo.WindowsVersion));

    [RelayCommand]
    private void SuggestIdea() => _links.Open(FeedbackLinks.NewIssue(FeedbackKind.Idea, AppInfo.Version, AppInfo.WindowsVersion));

    [RelayCommand]
    private void OpenRepository() => _links.Open(FeedbackLinks.RepositoryUrl);

    [RelayCommand]
    private void OpenLicense() => _links.Open($"{FeedbackLinks.RepositoryUrl}/blob/main/LICENSE.txt");

    [RelayCommand]
    private void OpenThirdParty() => _links.Open($"{FeedbackLinks.RepositoryUrl}/blob/main/THIRD-PARTY-NOTICES.md");

    [RelayCommand]
    private void OpenPrivacy() => _links.Open($"{FeedbackLinks.RepositoryUrl}/blob/main/PRIVACY.md");

    /// <summary>Al cambiar de idioma.</summary>
    public void RefreshTexts() => OnPropertyChanged(nameof(VersionText));

    // Las notas de docs/notas-version van dentro del .exe (EmbeddedResource «ReleaseNotes.X.Y.Z.md» en el .csproj)
    private static IReadOnlyList<ReleaseNotesViewModel> LoadReleaseNotes()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var entries = new List<ReleaseNotesEntry>();
        foreach (var name in assembly.GetManifestResourceNames().Where(name => name.StartsWith(NotesResourcePrefix, StringComparison.Ordinal) && name.EndsWith(".md", StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name);
            if (stream is null)
            {
                continue;
            }

            using var reader = new StreamReader(stream);
            var version = name[NotesResourcePrefix.Length..^".md".Length];
            entries.Add(ReleaseNotes.Parse(version, reader.ReadToEnd()));
        }

        return [.. ReleaseNotes.Newest(entries).Select(entry => new ReleaseNotesViewModel(entry))];
    }
}

/// <summary>Las notas de una versión, como se enseñan en «Novedades».</summary>
public sealed class ReleaseNotesViewModel(ReleaseNotesEntry entry)
{
    public string Version => entry.Version;

    public IReadOnlyList<NoteBlockViewModel> Blocks { get; } = [.. entry.Blocks.Select(block => new NoteBlockViewModel(block))];
}

/// <summary>Un trozo de las notas (la plantilla elige cómo se ve según su tipo).</summary>
public sealed class NoteBlockViewModel(NoteBlock block)
{
    public string Text => block.Text;

    public bool IsHeading => block.Kind == NoteBlockKind.Heading;

    public bool IsBullet => block.Kind == NoteBlockKind.Bullet;

    public bool IsParagraph => block.Kind == NoteBlockKind.Paragraph;
}
