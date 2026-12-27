namespace Revit.Linter.Presentation.ViewModels;

/// <summary>
/// Selects the findings a report action applies to when it is applied to more than one finding.
/// </summary>
public enum ReportActionScope
{
    /// <summary>Findings that pass the current search, filters and document selection.</summary>
    VisibleRows,

    /// <summary>Findings whose rows are selected in the table.</summary>
    SelectedRows,

    /// <summary>Findings whose target element is selected in the active document.</summary>
    SelectedElements,

    /// <summary>Findings whose target element belongs to the active view.</summary>
    ActiveView,

    /// <summary>All findings of the check in the report document.</summary>
    AllFindings
}
