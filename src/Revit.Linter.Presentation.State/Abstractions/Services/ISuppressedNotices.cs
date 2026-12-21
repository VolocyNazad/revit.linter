namespace Revit.Linter.Presentation.Abstractions.Services;

/// <summary>Remembers the notices the user asked not to show again.</summary>
/// <remarks>
/// A suppression is permanent and survives a restart. The identity belongs to the notice, so a dialog and an
/// inline alert can each own one without knowing how the other is drawn.
/// </remarks>
public interface ISuppressedNotices
{
    /// <summary>Gets whether the user asked not to show the notice with this identity.</summary>
    /// <param name="id">The stable identity of the notice.</param>
    bool IsSuppressed(string id);

    /// <summary>Remembers that the user asked not to show the notice with this identity again.</summary>
    /// <param name="id">The stable identity of the notice.</param>
    void Suppress(string id);
}
