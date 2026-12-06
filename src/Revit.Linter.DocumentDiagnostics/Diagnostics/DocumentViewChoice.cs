namespace Revit.Linter.DocumentDiagnostics.Diagnostics;

/// <summary>Collects the views a document setting accepts, in the order shown to the user.</summary>
internal static class DocumentViewChoice
{
    /// <summary>Returns the views accepted by the setting, sorted by name.</summary>
    /// <param name="document">The document that owns the views.</param>
    /// <param name="isAcceptable">Reports whether the setting accepts the view.</param>
    /// <returns>The identifiers of the acceptable views.</returns>
    public static IReadOnlyList<ElementId> GetAcceptedViewIds(
        Document document, Func<ElementId, bool> isAcceptable)
    {
        List<(ElementId Id, string Name)> accepted = [];
        foreach (View view in new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>())
        {
            // A view that became stale between the collector run and the read is skipped rather
            // than failing the whole fix.
            try
            {
                if (!isAcceptable(view.Id)) continue;
                accepted.Add((view.Id, view.Name));
            }
            catch (Exception)
            {
                // An unreadable view cannot be chosen, so it is left out.
            }
        }

        return accepted
            .OrderBy(view => view.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(view => view.Id)
            .ToArray();
    }
}
