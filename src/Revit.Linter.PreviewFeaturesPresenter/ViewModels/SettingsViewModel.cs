using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Localization;

namespace Revit.Linter.PreviewFeaturesPresenter.ViewModels;

/// <summary>Shows the settings and switches the experimental features.</summary>
/// <remarks>
/// The mode is the user's consent to the features that are still in development. While it is off, the
/// controls of those features stay hidden, so the option explains what turning it on adds.
/// </remarks>
[GenerateLocalizedProperties]
internal sealed partial class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly IPreviewFeaturesMode _mode;

    /// <summary>Initializes the settings view model from the stored mode.</summary>
    /// <param name="mode">Stores and publishes the user's choice.</param>
    public SettingsViewModel(IPreviewFeaturesMode mode)
    {
        _mode = mode;
        IsEnabled = mode.IsEnabled;
        mode.Changed += Mode_Changed;
    }

    /// <summary>Raised when the user asks to close the window.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Gets or sets whether the experimental features are enabled.</summary>
    [ObservableProperty]
    public partial bool IsEnabled { get; set; }
    partial void OnIsEnabledChanged(bool value) => _mode.SetEnabled(value);

    /// <summary>Closes the window.</summary>
    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);

    private void Mode_Changed(object? sender, EventArgs args) => IsEnabled = _mode.IsEnabled;

    /// <inheritdoc />
    public void Dispose() => _mode.Changed -= Mode_Changed;
}
