using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.Presentation.Models;

/// <summary>Stores the notices the user asked not to show again.</summary>
/// <remarks>
/// One file serves every Revit version, like <c>columns.yml</c>. An identity absent from the list keeps its
/// notice visible.
/// </remarks>
[StoreFile("suppressedNotices.yml")]
public sealed class SuppressedNoticesSettings
{
    /// <summary>Gets or sets the stable identities of the suppressed notices.</summary>
    public List<string> Ids { get; set; } = [];
}
