using CommunityToolkit.Mvvm.Input;

namespace Revit.Linter.DiagnosticReportPresenter.ViewModels;

internal sealed partial class FixViewModel
{
    public object? Icon { get; init; }

    public required string Title
    {
        get => TitleProvider?.Invoke() ?? field;
        init => field = value;
    }

    public Func<string>? TitleProvider { get; init; }

    public bool IsChecked
    {
        get => IsCheckedProvider?.Invoke() ?? field;
        init => field = value;
    }

    public Func<bool>? IsCheckedProvider { get; init; }

    public Func<CancellationToken, Task>? FixDelegate { get; init; }
    public Func<IReadOnlyList<FixViewModel>>? ChildrenFactory { get; init; }
    public IReadOnlyList<FixViewModel> Children => field ??= ChildrenFactory?.Invoke() ?? [];

    #region [Fix] Command - Apply fix

    [RelayCommand]
    private async Task Fix(CancellationToken cancellationToken)
    {
        if (FixDelegate is not null)
            await FixDelegate(cancellationToken);
    }

    #endregion
}
