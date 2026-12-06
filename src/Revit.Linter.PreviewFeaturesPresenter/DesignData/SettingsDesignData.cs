#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Localization;
using System.Windows.Input;

namespace Revit.Linter.PreviewFeaturesPresenter.DesignData;

/// <summary>Supplies representative content for the settings window in the XAML designer.</summary>
public sealed class SettingsDesignData
{
    private const string ResourceBaseName =
        "Revit.Linter.Localization.PreviewFeaturesPresenter.ViewModels.SettingsViewModel";

    /// <summary>Gets or sets whether the experimental features are enabled in the sample.</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Gets or sets whether the sample opens a report after export.</summary>
    public bool OpenAfterExport { get; set; } = true;

    /// <summary>Gets the sample window title.</summary>
    public string SettingsTitle => LocalizationResourceReader.GetString(ResourceBaseName, "settings_title");

    /// <summary>Gets the sample heading of the experimental-features section.</summary>
    public string ExperimentalFeaturesSectionTitle =>
        LocalizationResourceReader.GetString(ResourceBaseName, "experimentalFeaturesSection_title");

    /// <summary>Gets the sample label of the experimental-features option.</summary>
    public string ExperimentalFeaturesLabel =>
        LocalizationResourceReader.GetString(ResourceBaseName, "experimentalFeatures_label");

    /// <summary>Gets the sample tooltip of the experimental-features option.</summary>
    public string ExperimentalFeaturesDescription =>
        LocalizationResourceReader.GetString(ResourceBaseName, "experimentalFeatures_description");

    /// <summary>Gets the sample heading of the reports section.</summary>
    public string ReportsSectionTitle =>
        LocalizationResourceReader.GetString(ResourceBaseName, "reportsSection_title");

    /// <summary>Gets the sample label of the open-after-export option.</summary>
    public string OpenAfterExportLabel =>
        LocalizationResourceReader.GetString(ResourceBaseName, "openAfterExport_label");

    /// <summary>Gets the sample tooltip of the open-after-export option.</summary>
    public string OpenAfterExportDescription =>
        LocalizationResourceReader.GetString(ResourceBaseName, "openAfterExport_description");

    /// <summary>Gets the sample label of the reset button.</summary>
    public string ResetText => LocalizationResourceReader.GetString(ResourceBaseName, "reset_text");

    /// <summary>Gets the sample tooltip of the reset button.</summary>
    public string ResetDescription => LocalizationResourceReader.GetString(ResourceBaseName, "reset_description");

    /// <summary>Gets the sample label of the close button.</summary>
    public string CloseText => LocalizationResourceReader.GetString(ResourceBaseName, "close_text");

    /// <summary>Gets the command of the reset button.</summary>
    public ICommand ResetCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command of the close button.</summary>
    public ICommand CloseCommand { get; } = new RelayCommand(() => { });
}
