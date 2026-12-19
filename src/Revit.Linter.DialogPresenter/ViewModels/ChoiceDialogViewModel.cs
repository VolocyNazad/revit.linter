using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.DialogPresenter.Infrastructure;
using Revit.Linter.Localization;
using System.Windows;

namespace Revit.Linter.DialogPresenter.ViewModels;

[GenerateLocalizedProperties]
internal sealed partial class ChoiceDialogViewModel : ObservableObject, IChoiceDialog
{
    private readonly DialogWindowFactory _windowFactory;

    public ChoiceDialogViewModel(DialogWindowFactory windowFactory)
    {
        _windowFactory = windowFactory;
    }

    [ObservableProperty]
    public partial string? Content { get; private set; }

    [ObservableProperty]
    public partial string? SelectLabel { get; private set; }

    [ObservableProperty]
    public partial string? ConfirmButtonText { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<string>? Options { get; private set; }

    [ObservableProperty]
    public partial int SelectedIndex { get; set; }

    /// <summary>
    /// Gets the dialog result requested by the close commands; the window behavior applies it.
    /// </summary>
    [ObservableProperty]
    public partial bool? DialogResult { get; private set; }

    #region [Confirm] Command - Confirm

    /// <summary>Closes the dialog and applies the selected option.</summary>
    [RelayCommand]
    private void Confirm() => DialogResult = true;

    #endregion

    public Task<int?> Show(ChoiceDialogRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Options.Count == 0) return Task.FromResult<int?>(null);

        Content = request.Content;
        SelectLabel = request.SelectLabel;
        ConfirmButtonText = request.ConfirmButtonText;
        Options = request.Options;
        int selectedIndex = request.SelectedIndex;
        if (selectedIndex < 0) selectedIndex = 0;
        else if (selectedIndex >= request.Options.Count) selectedIndex = request.Options.Count - 1;
        SelectedIndex = selectedIndex;
        DialogResult = null;

        Window window = _windowFactory.CreateChoiceDialog(this);

        using CancellationTokenRegistration registration = cancellationToken.Register(
            () => _ = window.Dispatcher.InvokeAsync(window.Close));

        bool? result = window.ShowDialog();
        int resultIndex = SelectedIndex;

        Content = null;
        SelectLabel = null;
        ConfirmButtonText = null;
        Options = null;
        SelectedIndex = 0;
        DialogResult = null;

        return Task.FromResult(result == true ? (int?)resultIndex : null);
    }
}
