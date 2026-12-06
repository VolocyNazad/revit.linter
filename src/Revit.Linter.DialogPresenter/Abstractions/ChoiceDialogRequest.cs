namespace Revit.Linter.DialogPresenter.Abstractions;

/// <summary>
/// Describes the content and the list of options displayed by a choice dialog.
/// </summary>
/// <param name="Content">The content to display above the list.</param>
/// <param name="SelectLabel">The label of the list.</param>
/// <param name="ConfirmButtonText">The label of the button that applies the choice.</param>
/// <param name="Options">The options shown in the list, in display order.</param>
/// <param name="SelectedIndex">The index of the option selected when the dialog opens.</param>
public sealed record ChoiceDialogRequest(
    string Content,
    string SelectLabel,
    string ConfirmButtonText,
    IReadOnlyList<string> Options,
    int SelectedIndex = 0);
