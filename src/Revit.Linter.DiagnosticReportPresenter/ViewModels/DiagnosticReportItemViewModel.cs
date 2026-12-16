using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Behaviors;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.Localization;
using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.DiagnosticReportPresenter.ViewModels;

internal sealed partial class DiagnosticReportItemViewModel : ReportRowViewModel, IHasDiagnosticCode
{
    public required DiagnosticSeverity Severity { get; init; }
    public string SeverityText => field ??= DiagnosticSeverityLocalizations.GetString(Severity.ToString());
    public required object? Target { get; init; }
    public required object[]? TargetDependencies { get; init; }
    public required ElementId? TargetElementId { get; init; }
    public required ElementId[] TargetDependencyElementIds { get; init; }
    public required bool IsObsolete { get; init; }
    public required string ObsoleteDescription { get; init; }

    /// <summary>Gets whether an ignore entry hides the finding.</summary>
    [ObservableProperty]
    public partial bool IsIgnored { get; private set; }

    /// <summary>Gets whether a document-level ignore entry hides the finding.</summary>
    [ObservableProperty]
    public partial bool IsDocumentIgnored { get; private set; }

    /// <summary>Changes whether an ignore entry hides the finding and refreshes its menu.</summary>
    /// <param name="isIgnored">Whether an ignore entry hides the finding.</param>
    /// <param name="isDocumentIgnored">Whether a document-level ignore entry hides the finding.</param>
    public void SetIgnoredState(bool isIgnored, bool isDocumentIgnored)
    {
        if (IsIgnored == isIgnored && IsDocumentIgnored == isDocumentIgnored) return;

        IsIgnored = isIgnored;
        IsDocumentIgnored = isDocumentIgnored;
        _fixesCreated = false;
        _fixes = null;
        OnPropertyChanged(nameof(Fixes));
        OnPropertyChanged(nameof(HasFixes));
        OnPropertyChanged(nameof(HasMultipleFixes));
    }
    /// <summary>Gets the tags of the diagnostic that reported the finding.</summary>
    public required IReadOnlyList<string> Tags { get; init; }
    /// <summary>Gets the tags as one text, used to sort the column.</summary>
    public string TagsText => field ??= string.Join(", ", Tags);
    /// <summary>Gets the source report; fixes and visualizations read it lazily on first use.</summary>
    public required DiagnosticReport Report { get; init; }
    /// <summary>Gets the report view model that creates the row's fixes and visualizations.</summary>
    public required DiagnosticReportViewModel Owner { get; init; }

    // Fixes and visualizations are built on first use rather than with the row. A report can hold tens
    // of thousands of rows, each fix owns an icon control and several delegates, and only the rows the
    // list actually shows, or the user acts on, ever need them.
    private bool _fixesCreated;
    private IReadOnlyList<FixViewModel>? _fixes;
    private IReadOnlyList<VisualizationPipelineViewModel>? _visualizationPipelines;

    public IReadOnlyList<FixViewModel>? Fixes
    {
        get
        {
            if (!_fixesCreated)
            {
                try
                {
                    _fixes = Owner.CreateFixes(Report, IsIgnored, IsDocumentIgnored);
                }
                catch (Autodesk.Revit.Exceptions.InvalidObjectException)
                {
                    // The report target was deleted or undone after the row was created. A row
                    // without fixes stays visible instead of breaking the bound list.
                    _fixes = Array.Empty<FixViewModel>();
                }
                _fixesCreated = true;
            }

            return _fixes;
        }
    }

    public IReadOnlyList<VisualizationPipelineViewModel> VisualizationPipelines
        => _visualizationPipelines ??= CreateVisualizationPipelinesSafe();

    private IReadOnlyList<VisualizationPipelineViewModel> CreateVisualizationPipelinesSafe()
    {
        try
        {
            return Owner.CreateVisualizationPipelines(Report);
        }
        catch (Autodesk.Revit.Exceptions.InvalidObjectException)
        {
            // Same stale-target race as for fixes: the row stays visible without visualizations.
            return Array.Empty<VisualizationPipelineViewModel>();
        }
    }
    public bool HasFixes => Fixes is { Count: > 0 };

    /// <summary>
    /// Gets whether the finding offers more than one fix, so the fix button opens a menu instead of running a fix.
    /// </summary>
    /// <remarks>
    /// Evaluating this property builds the fix list on first use, same as <see cref="HasFixes"/>;
    /// the list is created once and then kept.
    /// </remarks>
    public bool HasMultipleFixes => Fixes is { Count: > 1 };

    /// <summary>Gets whether the show button is enabled for the row.</summary>
    /// <remarks>
    /// The presenter decides this when it creates the row, so scrolling never builds the pipelines.
    /// <see cref="VisualizationPipelines"/> is built when the menu opens or a visualization runs.
    /// </remarks>
    public required bool HasVisualizationPipelines { get; init; }

    /// <summary>
    /// Gets whether the finding offers more than one visualization, so the show button opens a menu instead of showing directly.
    /// </summary>
    public required bool HasMultipleVisualizationPipelines { get; init; }

    [ObservableProperty]
    private bool _hasActiveVisualization;

    /// <summary>
    /// Marks the pipelines matching the currently applied visualization, if any.
    /// </summary>
    /// <remarks>
    /// The report view-model calls this for every row after the active visualization changes and for
    /// each row a live check adds. A row that cannot be the active one and whose pipelines were never
    /// built keeps no state; the row that matches builds them so its eye shows the active visualization.
    /// </remarks>
    public void RefreshVisualizationState(
        string? activeDocumentTitle,
        string? activeCode,
        ElementId? activeTargetId,
        string? activeTitle)
    {
        // The live check recreates the row of a changed target, so the row object and its pipeline
        // objects are new while the visualization is still applied. The match therefore uses the data
        // that describes the finding and the pipeline, not the object identity.
        bool mayBeActive = activeCode is not null
            && activeDocumentTitle is not null
            && string.Equals(activeDocumentTitle, DocumentTitle, StringComparison.Ordinal)
            && string.Equals(activeCode, Code, StringComparison.Ordinal)
            && activeTargetId?.Equals(TargetElementId) == true;

        if (!mayBeActive && _visualizationPipelines is null)
        {
            HasActiveVisualization = false;
            return;
        }

        bool hasActive = false;
        foreach (VisualizationPipelineViewModel pipeline in VisualizationPipelines)
        {
            bool isActive = mayBeActive
                && string.Equals(activeTitle, pipeline.Title, StringComparison.Ordinal)
                && string.Equals(activeCode, pipeline.Pipeline.Identity.Code, StringComparison.Ordinal);
            pipeline.IsActive = isActive;
            hasActive |= isActive;
        }

        HasActiveVisualization = hasActive;
    }

    [RelayCommand]
    private void OpenDocumentation() => Owner.OpenDocumentation(Report.Code);

    protected override void OnAccentElement(ElementId elementId) => Owner.SelectElement(elementId);

    /// <summary>
    /// Runs the only fix of the finding; when several fixes exist the button opens their menu instead.
    /// </summary>
    /// <remarks>
    /// The menu itself is opened by a button behavior bound to <see cref="HasMultipleFixes"/>,
    /// so this command stays a no-op for several fixes and never touches view state.
    /// </remarks>
    [RelayCommand]
    private async Task ShowPrimaryFix(CancellationToken cancellationToken)
    {
        IReadOnlyList<FixViewModel>? fixes = Fixes;
        if (fixes is { Count: 1 })
            await fixes[0].FixCommand.ExecuteAsync(null);
    }

    [RelayCommand(CanExecute = nameof(HasVisualizationPipelines))]
    private async Task ShowVisualization(CancellationToken cancellationToken)
    {
        if (VisualizationPipelines.Count > 0)
            await VisualizationPipelines[0].Show(cancellationToken);
    }
}
