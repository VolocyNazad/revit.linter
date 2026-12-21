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
internal sealed partial class DialogViewModel : ObservableObject, IDialog
{
    private readonly DialogWindowFactory _windowFactory;
    private readonly ISuppressedNotices _suppressedNotices;
    private string? _suppressionId;

    public DialogViewModel(DialogWindowFactory windowFactory, ISuppressedNotices suppressedNotices)
    {
        _windowFactory = windowFactory;
        _suppressedNotices = suppressedNotices;
    }

    [ObservableProperty]
    public partial object? Content { get; private set; }

    /// <summary>Gets whether the dialog offers the "Don't show again" choice.</summary>
    [ObservableProperty]
    public partial bool CanSuppress { get; private set; }

    /// <summary>Gets or sets whether the user asked not to show this dialog again.</summary>
    [ObservableProperty]
    public partial bool IsDontShowAgain { get; set; }

    public Task Show(DialogRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _suppressionId = request.SuppressionId;
        CanSuppress = !string.IsNullOrWhiteSpace(request.SuppressionId);
        IsDontShowAgain = false;
        if (CanSuppress && _suppressedNotices.IsSuppressed(request.SuppressionId!))
            return Task.CompletedTask;

        Content = request.Content;

        Window window = _windowFactory.CreateDialog(this);

        using CancellationTokenRegistration registration = cancellationToken.Register(
            () => _ = window.Dispatcher.InvokeAsync(window.Close));
        window.ShowDialog();

        Content = null;
        _suppressionId = null;
        CanSuppress = false;
        IsDontShowAgain = false;

        return Task.CompletedTask;
    }

    public Task Show(object content, CancellationToken cancellationToken = default) =>
        Show(new DialogRequest(content), cancellationToken);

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
