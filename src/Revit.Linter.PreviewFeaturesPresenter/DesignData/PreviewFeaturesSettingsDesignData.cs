#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Localization;
using System.Windows.Input;

namespace Revit.Linter.PreviewFeaturesPresenter.DesignData;

/// <summary>Supplies representative content for the settings window in the XAML designer.</summary>
public sealed class PreviewFeaturesSettingsDesignData
{
    private const string ResourceBaseName =
        "Revit.Linter.Localization.PreviewFeaturesPresenter.ViewModels.PreviewFeaturesSettingsViewModel";

    /// <summary>Gets or sets whether the preview features are enabled in the sample.</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Gets the sample window title.</summary>
    public string SettingsTitle => LocalizationResourceReader.GetString(ResourceBaseName, "settings_title");

    /// <summary>Gets the sample description of the mode.</summary>
    public string SettingsDescription =>
        LocalizationResourceReader.GetString(ResourceBaseName, "settings_description");

    /// <summary>Gets the sample label of the mode switch.</summary>
    public string EnableLabel => LocalizationResourceReader.GetString(ResourceBaseName, "enable_label");

    /// <summary>Gets the sample description of the mode switch.</summary>
    public string EnableDescription =>
        LocalizationResourceReader.GetString(ResourceBaseName, "enable_description");

    /// <summary>Gets the sample warning.</summary>
    public string WarningText => LocalizationResourceReader.GetString(ResourceBaseName, "warning_text");

    /// <summary>Gets the sample label of the close button.</summary>
    public string CloseText => LocalizationResourceReader.GetString(ResourceBaseName, "close_text");

    /// <summary>Gets the sample feature list.</summary>
    public IReadOnlyList<FeatureSample> Features { get; } =
    [
        new FeatureSample(
            LocalizationResourceReader.GetString(ResourceBaseName, "batchCheckFeature_title"),
            LocalizationResourceReader.GetString(ResourceBaseName, "batchCheckFeature_description")),
    ];

    /// <summary>Gets the command of the close button.</summary>
    public ICommand CloseCommand { get; } = new RelayCommand(() => { });

    /// <summary>A sample row of the feature list.</summary>
    /// <param name="Title">The name of the feature.</param>
    /// <param name="Description">The one-line description of the feature.</param>
    public sealed record FeatureSample(string Title, string Description);
}
