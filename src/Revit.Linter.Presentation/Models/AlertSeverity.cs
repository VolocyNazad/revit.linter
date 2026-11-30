namespace Revit.Linter.Presentation.Models;

/// <summary>Names the visual tone of an inline alert.</summary>
public enum AlertSeverity
{
    /// <summary>Neutral information.</summary>
    Info,

    /// <summary>A completed action or a good state.</summary>
    Success,

    /// <summary>Something needs attention but does not block the work.</summary>
    Warning,

    /// <summary>Something failed or blocks the work.</summary>
    Error,
}
