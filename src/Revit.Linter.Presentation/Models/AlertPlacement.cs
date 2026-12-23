namespace Revit.Linter.Presentation.Models;

/// <summary>Names the pane that shows an inline alert.</summary>
public enum AlertPlacement
{
    /// <summary>The Diagnostics pane.</summary>
    Diagnostics,

    /// <summary>The Diagnostic reports pane.</summary>
    DiagnosticReport,

    /// <summary>The Fix reports pane.</summary>
    FixReport,

    /// <summary>The Ignoring pane.</summary>
    IgnoreList,

    /// <summary>The trigger schedule pane.</summary>
    Triggers,
}
