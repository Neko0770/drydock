using Drydock.Core.Apps;

namespace Drydock.Core.Leftovers;

/// <summary>Lee del disco y del registro lo que podría ser residuo de una app. Solo lee: nunca toca nada.</summary>
public interface ILeftoverCandidateSource
{
    /// <summary>Las carpetas importantes de este PC (para <see cref="ProtectedPaths"/>).</summary>
    KnownFolders Folders { get; }

    Task<IReadOnlyList<LeftoverCandidate>> ReadAsync(InstalledApp app, CancellationToken cancellationToken = default);
}
