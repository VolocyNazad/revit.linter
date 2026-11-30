namespace Revit.Linter.DialogPresenter.Abstractions;

/// <summary>
/// Describes the content displayed by an informational dialog.
/// </summary>
/// <param name="Content">The content to display.</param>
/// <param name="SuppressionId">
/// The stable identity of the dialog for "Don't show again"; when the user suppressed it earlier, the dialog is
/// not shown.
/// </param>
public sealed record DialogRequest(object Content, string? SuppressionId = null);
