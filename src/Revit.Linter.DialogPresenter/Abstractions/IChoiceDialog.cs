namespace Revit.Linter.DialogPresenter.Abstractions;

/// <summary>
/// A dialog with a list of options and two buttons: confirm and close.
/// It returns the index of the option the user chose.
/// </summary>
public interface IChoiceDialog
{
    /// <summary>
    /// Shows the dialog and returns the index of the option the user chose.
    /// </summary>
    /// <param name="request">The choice dialog request.</param>
    /// <param name="cancellationToken">A token that cancels the display operation.</param>
    /// <returns>
    /// The index of the chosen option, or <see langword="null"/> when the user closed the dialog
    /// without confirming or the display was cancelled through <paramref name="cancellationToken"/>.
    /// </returns>
    Task<int?> Show(ChoiceDialogRequest request, CancellationToken cancellationToken = default);
}
