using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Revit.Linter.DiagnosticReportPresenter.ViewModels;

internal sealed partial class VisualizationPipelineViewModel : ObservableObject
{
    public required string Title { get; init; }
    public required IElementVisualizationPipeline Pipeline { get; init; }
    public required Func<bool, CancellationToken, Task> ShowDelegate { get; init; }

    [ObservableProperty]
    private bool _isActive;

    #region [Show] Command - Show

    [RelayCommand]
    public async Task Show(CancellationToken cancellationToken)
        => await ShowDelegate(false, cancellationToken);

    #endregion

    #region [ShowFromMenu] Command - Show from menu

    [RelayCommand]
    private async Task ShowFromMenu(CancellationToken cancellationToken)
        => await ShowDelegate(true, cancellationToken);

    #endregion
}
