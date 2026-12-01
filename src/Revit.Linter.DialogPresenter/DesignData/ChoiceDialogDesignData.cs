#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Localization;
using System.Windows.Input;

namespace Revit.Linter.DialogPresenter.DesignData;

/// <summary>Provides representative sample values for <see cref="Views.ChoiceDialogView"/> in the XAML designer.</summary>
internal sealed class ChoiceDialogDesignData
{
    private const string ResourceBaseName = "Revit.Linter.Localization.DialogPresenter.ViewModels.ChoiceDialogViewModel";

    /// <summary>Gets the sample question, rendered through the string template of the view.</summary>
    public string Content => "Choose the view Revit uses to generate the document preview.";

    /// <summary>Gets the sample label of the option list.</summary>
    public string SelectLabel => "Preview view";

    /// <summary>Gets the sample confirmation button text; the view model receives it from the caller.</summary>
    public string ConfirmButtonText => "Set";

    /// <summary>Gets the sample options shown in the list.</summary>
    public IReadOnlyList<string> Options { get; } = ["Level 1", "Level 2", "3D view"];

    /// <summary>Gets or sets the sample selected option.</summary>
    public int SelectedIndex { get; set; }

    /// <summary>Gets the localized close button text.</summary>
    public string CloseButtonText => LocalizationResourceReader.GetString(ResourceBaseName, "closeButton_text");

    /// <summary>Gets the dialog result the window behavior applies; no preset result is shown.</summary>
    public bool? DialogResult => null;

    /// <summary>Gets the command that closes the dialog and applies the selected option.</summary>
    public ICommand ConfirmCommand { get; } = new RelayCommand(() => { });
}
