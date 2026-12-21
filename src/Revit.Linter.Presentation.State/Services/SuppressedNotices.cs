using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using Toolkit.ValueStore.Abstractions;
using Revit.Linter.Presentation.Abstractions.Services;

namespace Revit.Linter.Presentation.Services;

/// <summary>
/// Keeps the notices the user asked not to show again and persists them to <c>suppressedNotices.yml</c>.
/// </summary>
internal sealed class SuppressedNotices : ISuppressedNotices
{
    private readonly IValueStore<SuppressedNoticesSettings> _store;

    /// <summary>Initializes the service from the saved suppressions.</summary>
    /// <param name="store">Persists the suppressed notice identities.</param>
    public SuppressedNotices(IValueStore<SuppressedNoticesSettings> store) =>
        _store = store ?? throw new ArgumentNullException(nameof(store));

    /// <inheritdoc />
    public bool IsSuppressed(string id) =>
        !string.IsNullOrWhiteSpace(id)
        && _store.CurrentValue.Ids.Contains(id, StringComparer.Ordinal);

    /// <inheritdoc />
    public void Suppress(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return;

        _store.Update(settings =>
        {
            if (!settings.Ids.Contains(id, StringComparer.Ordinal))
                settings.Ids.Add(id);
        });
    }
}
