#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.
using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using Revit.Linter.PracticalTourPresenter.ViewModels;

namespace Revit.Linter.PracticalTourPresenter.DesignData;

/// <summary>Provides representative sample values for <see cref="Views.PracticalTourView"/> in the XAML designer.</summary>
internal sealed class PracticalTourDesignData
{
    /// <summary>Gets the sample tour title.</summary>
    public string TitleText => PracticalTourViewModel.Strings.TitleText;

    /// <summary>Gets the sample tour steps; the search-and-filters step is the current one.</summary>
    public IReadOnlyList<PracticalTourStepDesignData> Steps { get; } =
    [
        new(PracticalTourViewModel.Strings.OpenDocumentStepText, PracticalTourViewModel.Strings.OpenDocumentText, false, true, false),
        new(PracticalTourViewModel.Strings.SearchAndFiltersStepText, PracticalTourViewModel.Strings.SearchAndFiltersText, true, false, false),
        new(PracticalTourViewModel.Strings.OpenConfigurationFolderStepText, PracticalTourViewModel.Strings.OpenConfigurationFolderText, false, false, false),
        new(PracticalTourViewModel.Strings.SelectDiagnosticStepText, PracticalTourViewModel.Strings.SelectDiagnosticText, false, false, false),
        new(PracticalTourViewModel.Strings.RunDiagnosticsStepText, PracticalTourViewModel.Strings.RunDiagnosticsText, false, false, false),
        new(PracticalTourViewModel.Strings.InspectFindingStepText, PracticalTourViewModel.Strings.InspectFindingText, false, false, false),
        new(PracticalTourViewModel.Strings.OpenHelpStepText, PracticalTourViewModel.Strings.OpenHelpText, false, false, false),
        new(PracticalTourViewModel.Strings.ShowElementStepText, PracticalTourViewModel.Strings.ShowElementText, false, false, false),
        new(PracticalTourViewModel.Strings.SelectVisualizationStepText, PracticalTourViewModel.Strings.SelectVisualizationText, false, false, false),
        new(PracticalTourViewModel.Strings.NavigateFindingsStepText, PracticalTourViewModel.Strings.NavigateFindingsText, false, false, false),
        new(PracticalTourViewModel.Strings.InspectFixesStepText, PracticalTourViewModel.Strings.UnderstandFixText, false, false, false),
        new(PracticalTourViewModel.Strings.FixListStepText, PracticalTourViewModel.Strings.FixListText, false, false, false),
        new(PracticalTourViewModel.Strings.UnderstandIgnoreStepText, PracticalTourViewModel.Strings.UnderstandIgnoreText, false, false, false),
        new(PracticalTourViewModel.Strings.IgnoreListStepText, PracticalTourViewModel.Strings.IgnoreListText, false, false, false),
        new(PracticalTourViewModel.Strings.ExportReportStepText, PracticalTourViewModel.Strings.ExportReportText, false, false, false),
        new(PracticalTourViewModel.Strings.ExportReportAnotherFormatStepText, PracticalTourViewModel.Strings.ExportReportAnotherFormatText, false, false, false),
    ];

    /// <summary>Gets the localized stop button text.</summary>
    public string StopText => PracticalTourViewModel.Strings.StopText;

    /// <summary>Gets the localized restart button text.</summary>
    public string RestartText => PracticalTourViewModel.Strings.RestartText;

    /// <summary>Gets the localized opt-out button text.</summary>
    public string OptOutText => PracticalTourViewModel.Strings.OptOutText;

    /// <summary>Gets the command that pauses the practical tour; it does nothing in the designer.</summary>
    public ICommand StopCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that restarts the practical tour; it does nothing in the designer.</summary>
    public ICommand RestartCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that disables the practical tour; it does nothing in the designer.</summary>
    public ICommand OptOutCommand { get; } = new RelayCommand(() => { });
}

/// <summary>Describes one sample row of the practical tour.</summary>
/// <param name="Title">The step title shown in the tour list.</param>
/// <param name="Instruction">The instruction of the current step.</param>
/// <param name="IsCurrent">A value indicating whether the step is the current one.</param>
/// <param name="IsCompleted">A value indicating whether the step has been completed.</param>
/// <param name="IsUnavailable">A value indicating whether the step cannot be completed in the current run.</param>
internal sealed record PracticalTourStepDesignData(
    string Title,
    string Instruction,
    bool IsCurrent,
    bool IsCompleted,
    bool IsUnavailable);
