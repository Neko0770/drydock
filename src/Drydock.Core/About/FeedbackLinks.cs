namespace Drydock.Core.About;

/// <summary>Qué quiere contar el usuario.</summary>
public enum FeedbackKind
{
    Bug,
    Idea,
}

/// <summary>
/// Los comentarios van a GitHub (issues del repo), con la versión de Drydock y de Windows ya escritas.
/// Drydock no envía nada por su cuenta: solo abre la página y el usuario decide qué publica.
/// </summary>
public static class FeedbackLinks
{
    public const string RepositoryUrl = "https://github.com/Neko0770/drydock";

    public static string NewIssue(FeedbackKind kind, string appVersion, string windowsVersion)
    {
        var template = kind == FeedbackKind.Bug ? "error.yml" : "idea.yml";
        return $"{RepositoryUrl}/issues/new?template={template}"
            + $"&version={Uri.EscapeDataString(appVersion)}"
            + $"&windows={Uri.EscapeDataString(windowsVersion)}";
    }
}
