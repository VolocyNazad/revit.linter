namespace Revit.Linter.DialogPresenter.Abstractions;

/// <summary>
/// Describes the content and confirmation action displayed by a confirmation dialog.
/// </summary>
/// <param name="Content">The content to display.</param>
/// <param name="ConfirmButtonText">The label of the confirmation button.</param>
/// <param name="SuppressionId">
/// The stable identity of the dialog for "Don't show again"; when the user suppressed it earlier, the dialog is
/// not shown and the confirmation counts as accepted.
/// </param>
public sealed record ConfirmationDialogRequest(
    object Content,
    string ConfirmButtonText,
    string? SuppressionId = null);
