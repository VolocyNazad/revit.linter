using Revit.Linter.Core.Abstractions.Models;
using System.Windows;
using System.Windows.Controls;

using VolocyNazad.Wpf.DependencyProperties;

namespace Revit.Linter.ThemeManaging.Controls;

/// <summary>
/// Selectable read-only text of a finding code, rendered with the obsolete and severity cues of its row.
/// </summary>
/// <remarks>
/// The shared style crosses out an obsolete code and colors a warning or error code by its severity.
/// The tooltip names the obsolete reason when the check is obsolete, and otherwise the severity text
/// when one is supplied. The view binds these values explicitly through the dependency properties of
/// the control instead of relying on implicit properties of the row data context.
/// </remarks>
[GenerateDependencyProperty<bool>(
    "IsObsolete",
    OnChanged = nameof(OnDisplayPropertyChanged),
    PropertyXmlDocumentation = "Gets or sets whether the finding belongs to an obsolete check.")]
[GenerateDependencyProperty<string>(
    "ObsoleteDescription",
    IsNullable = true,
    OnChanged = nameof(OnDisplayPropertyChanged),
    PropertyXmlDocumentation = "Gets or sets the explanation shown in the tooltip when the check is obsolete.")]
[GenerateDependencyProperty<DiagnosticSeverity>(
    "Severity",
    DefaultValueExpression = "global::Revit.Linter.Core.Abstractions.Models.DiagnosticSeverity.Message",
    PropertyXmlDocumentation = "Gets or sets the severity of the finding that determines the code color.")]
[GenerateDependencyProperty<string>(
    "SeverityText",
    IsNullable = true,
    OnChanged = nameof(OnDisplayPropertyChanged),
    PropertyXmlDocumentation = "Gets or sets the severity text shown in the tooltip when the check is not obsolete.")]
public sealed partial class FindingCodeText : TextBox
{
    private static void OnDisplayPropertyChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
        if (dependencyObject is FindingCodeText text) text.UpdateToolTip();
    }

    private void UpdateToolTip()
    {
        string? toolTip = IsObsolete ? ObsoleteDescription : SeverityText;
        if (!string.Equals(ToolTip as string, toolTip, StringComparison.Ordinal)) ToolTip = toolTip;
    }
}
