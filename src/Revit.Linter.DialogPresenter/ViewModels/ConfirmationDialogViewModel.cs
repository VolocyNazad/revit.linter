using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.DialogPresenter.Infrastructure;
using Revit.Linter.Localization;
using System.Windows;
using Revit.Linter.Presentation.Abstractions.Services;

namespace Revit.Linter.DialogPresenter.ViewModels;

[GenerateLocalizedProperties]
internal sealed partial class ConfirmationDialogViewModel : ObservableObject, IConfirmationDialog
{
    private readonly DialogWindowFactory _windowFactory;
    private readonly ISuppressedNotices _suppressedNotices;
    private string? _suppressionId;

    public ConfirmationDialogViewModel(
        DialogWindowFactory windowFactory,
        ISuppressedNotices suppressedNotices)
    {
        _windowFactory = windowFactory;
        _suppressedNotices = suppressedNotices;
    }

    [ObservableProperty]
    public partial object? Content { get; private set; }

    [ObservableProperty]
    public partial string? ConfirmButtonText { get; private set; }

    /// <summary>Gets whether the dialog offers the "Don't show again" choice.</summary>
    [ObservableProperty]
    public partial bool CanSuppress { get; private set; }

    /// <summary>Gets or sets whether the user asked not to show this dialog again.</summary>
    [ObservableProperty]
    public partial bool IsDontShowAgain { get; set; }

    /// <summary>
    /// Gets the dialog result requested by the close commands; the window behavior applies it.
    /// </summary>
    [ObservableProperty]
    public partial bool? DialogResult { get; private set; }

    #region [CloseWithResult] Command - Close with result

    /// <summary>Closes the dialog with the given result.</summary>
    [RelayCommand]
    private void CloseWithResult(bool result) => DialogResult = result;

    #endregion

    public Task<bool> Show(ConfirmationDialogRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _suppressionId = request.SuppressionId;
        CanSuppress = !string.IsNullOrWhiteSpace(request.SuppressionId);
        IsDontShowAgain = false;
        if (CanSuppress && _suppressedNotices.IsSuppressed(request.SuppressionId!))
            return Task.FromResult(true);

        Content = request.Content;
        ConfirmButtonText = request.ConfirmButtonText;
        DialogResult = null;

        Window window = _windowFactory.CreateConfirmationDialog(this);

        using CancellationTokenRegistration registration = cancellationToken.Register(
            () => _ = window.Dispatcher.InvokeAsync(window.Close));

        bool? result = window.ShowDialog();

        Content = null;
        ConfirmButtonText = null;
        _suppressionId = null;
        CanSuppress = false;
        IsDontShowAgain = false;
        DialogResult = null;

        return Task.FromResult(result == true);
    }

    #region [ApplySuppression] Command - Apply suppression

    /// <summary>Remembers the "Don't show again" choice when the dialog closes.</summary>
    [RelayCommand]
    private void ApplySuppression()
    {
        string? id = _suppressionId?.Trim();
        if (!IsDontShowAgain || id is null || id.Length == 0) return;
        _suppressedNotices.Suppress(id);
    }

    #endregion
}
