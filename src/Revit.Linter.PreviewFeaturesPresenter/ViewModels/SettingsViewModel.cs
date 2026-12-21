using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Localization;
using Revit.Linter.Presentation.Models;
using Toolkit.ValueStore.Abstractions;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;

namespace Revit.Linter.PreviewFeaturesPresenter.ViewModels;

/// <summary>Shows the settings and switches the experimental features.</summary>
/// <remarks>
/// The mode is the user's consent to the features that are still in development. While it is off, the
/// controls of those features stay hidden, so the option explains what turning it on adds. The window also
/// keeps the product settings that do not belong to a single feature, such as opening a report after export.
/// </remarks>
[GenerateLocalizedProperties]
internal sealed partial class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly IPreviewFeaturesMode _mode;
    private readonly IValueStore<ReportExportSettings> _reportExportSettings;

    /// <summary>Initializes the settings view model from the stored values.</summary>
    /// <param name="mode">Stores and publishes the user's choice.</param>
    /// <param name="reportExportSettings">Stores how an exported report is opened.</param>
    public SettingsViewModel(
        IPreviewFeaturesMode mode,
        IValueStore<ReportExportSettings> reportExportSettings)
    {
        _mode = mode;
        _reportExportSettings = reportExportSettings;
        IsEnabled = mode.IsEnabled;
        OpenAfterExport = reportExportSettings.CurrentValue.OpenAfterExport;
        mode.Changed += Mode_Changed;
    }

    /// <summary>Raised when the user asks to close the window.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Gets or sets whether the experimental features are enabled.</summary>
    [ObservableProperty]
    public partial bool IsEnabled { get; set; }
    partial void OnIsEnabledChanged(bool value) => _mode.SetEnabled(value);

    /// <summary>Gets or sets whether a saved report opens at once in its associated application.</summary>
    [ObservableProperty]
    public partial bool OpenAfterExport { get; set; }
    partial void OnOpenAfterExportChanged(bool value)
    {
        if (_reportExportSettings.CurrentValue.OpenAfterExport == value) return;
        _reportExportSettings.Update(settings => settings.OpenAfterExport = value);
    }

    #region [Reset] Command - Reset

    /// <summary>Restores every setting on this page to its default value.</summary>
    [RelayCommand]
    private void Reset()
    {
        IsEnabled = false;
        OpenAfterExport = true;
    }

    #endregion

    #region [Close] Command - Close

    /// <summary>Closes the window.</summary>
    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);

    #endregion

    private void Mode_Changed(object? sender, EventArgs args) => IsEnabled = _mode.IsEnabled;

    /// <inheritdoc />
    public void Dispose() => _mode.Changed -= Mode_Changed;
}
