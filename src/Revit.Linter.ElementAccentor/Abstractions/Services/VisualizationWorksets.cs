namespace Revit.Linter.ElementAccentor.Abstractions.Services;

/// <summary>Tells whether a view can be changed in a workshared document.</summary>
public static class VisualizationWorksets
{
    /// <summary>Stops the caller when another user owns the view.</summary>
    /// <exception cref="System.InvalidOperationException">Another user owns the view.</exception>
    /// <remarks>
    /// Revit reports a cached checkout status, so the check catches the common case of a view owned by
    /// another user before the visualization changes anything. Revit still makes the final decision
    /// when the view is written.
    /// </remarks>
    public static void EnsureEditable(Document document, View view)
    {
        if (!document.IsWorkshared) return;

        CheckoutStatus status =
            WorksharingUtils.GetCheckoutStatus(document, view.Id, out string owner);
        if (status != CheckoutStatus.OwnedByOtherUser) return;

        string ownerName = string.IsNullOrWhiteSpace(owner) ? "another user" : owner;
        throw new InvalidOperationException(
            $"The visualization view '{view.Name}' is owned by {ownerName}.");
    }
}
