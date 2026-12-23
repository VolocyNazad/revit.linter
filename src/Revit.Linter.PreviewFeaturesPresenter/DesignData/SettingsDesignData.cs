#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using Revit.Linter.PreviewFeaturesPresenter.ViewModels;

namespace Revit.Linter.PreviewFeaturesPresenter.DesignData;

/// <summary>Supplies representative content for the settings window in the XAML designer.</summary>
public sealed class SettingsDesignData
{
    /// <summary>Gets or sets whether the experimental features are enabled in the sample.</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Gets or sets whether the sample opens a report after export.</summary>
    public bool OpenAfterExport { get; set; } = true;

    /// <summary>Gets the sample window title.</summary>
    public string SettingsTitle => SettingsViewModel.Strings.SettingsTitle;

    /// <summary>Gets the sample heading of the experimental-features section.</summary>
    public string ExperimentalFeaturesSectionTitle =>
        SettingsViewModel.Strings.ExperimentalFeaturesSectionTitle;

    /// <summary>Gets the sample label of the experimental-features option.</summary>
    public string ExperimentalFeaturesLabel =>
        SettingsViewModel.Strings.ExperimentalFeaturesLabel;

    /// <summary>Gets the sample tooltip of the experimental-features option.</summary>
    public string ExperimentalFeaturesDescription =>
        SettingsViewModel.Strings.ExperimentalFeaturesDescription;

    /// <summary>Gets the sample heading of the reports section.</summary>
    public string ReportsSectionTitle =>
        SettingsViewModel.Strings.ReportsSectionTitle;

    /// <summary>Gets the sample label of the open-after-export option.</summary>
    public string OpenAfterExportLabel =>
        SettingsViewModel.Strings.OpenAfterExportLabel;

    /// <summary>Gets the sample tooltip of the open-after-export option.</summary>
    public string OpenAfterExportDescription =>
        SettingsViewModel.Strings.OpenAfterExportDescription;

    /// <summary>Gets the sample label of the reset button.</summary>
    public string ResetText => SettingsViewModel.Strings.ResetText;

    /// <summary>Gets the sample tooltip of the reset button.</summary>
    public string ResetDescription => SettingsViewModel.Strings.ResetDescription;

    /// <summary>Gets the sample label of the close button.</summary>
    public string CloseText => SettingsViewModel.Strings.CloseText;

    /// <summary>Gets the command of the reset button.</summary>
    public ICommand ResetCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command of the close button.</summary>
    public ICommand CloseCommand { get; } = new RelayCommand(() => { });
}
