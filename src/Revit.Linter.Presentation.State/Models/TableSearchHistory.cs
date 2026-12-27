namespace Revit.Linter.Presentation.Models;

/// <summary>
/// Stores the recent search texts of one table, newest first.
/// </summary>
public sealed class TableSearchHistory
{
    /// <summary>Gets or sets the table identifier, one of <see cref="TableColumnIds"/>.</summary>
    public string Table { get; set; } = string.Empty;

    /// <summary>Gets or sets the recent search texts, newest first.</summary>
    public List<string> Texts { get; set; } = [];
}
