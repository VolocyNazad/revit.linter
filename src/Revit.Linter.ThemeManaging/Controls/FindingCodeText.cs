using Revit.Linter.Core.Abstractions.Models;
using System.Windows;
using System.Windows.Controls;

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
public sealed class FindingCodeText : TextBox
{
    /// <summary>
    /// Identifies the <see cref="IsObsolete"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty IsObsoleteProperty = DependencyProperty.Register(
        nameof(IsObsolete),
        typeof(bool),
        typeof(FindingCodeText),
        new FrameworkPropertyMetadata(false, OnDisplayPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="ObsoleteDescription"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ObsoleteDescriptionProperty = DependencyProperty.Register(
        nameof(ObsoleteDescription),
        typeof(string),
        typeof(FindingCodeText),
        new FrameworkPropertyMetadata(null, OnDisplayPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="Severity"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty SeverityProperty = DependencyProperty.Register(
        nameof(Severity),
        typeof(DiagnosticSeverity),
        typeof(FindingCodeText),
        new FrameworkPropertyMetadata(DiagnosticSeverity.Message));

    /// <summary>
    /// Identifies the <see cref="SeverityText"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty SeverityTextProperty = DependencyProperty.Register(
        nameof(SeverityText),
        typeof(string),
        typeof(FindingCodeText),
        new FrameworkPropertyMetadata(null, OnDisplayPropertyChanged));

    /// <summary>Gets or sets whether the finding belongs to an obsolete check.</summary>
    public bool IsObsolete
    {
        get => (bool)GetValue(IsObsoleteProperty);
        set => SetValue(IsObsoleteProperty, value);
    }

    /// <summary>Gets or sets the explanation shown in the tooltip when the check is obsolete.</summary>
    public string? ObsoleteDescription
    {
        get => (string?)GetValue(ObsoleteDescriptionProperty);
        set => SetValue(ObsoleteDescriptionProperty, value);
    }

    /// <summary>Gets or sets the severity of the finding that determines the code color.</summary>
    public DiagnosticSeverity Severity
    {
        get => (DiagnosticSeverity)GetValue(SeverityProperty);
        set => SetValue(SeverityProperty, value);
    }

    /// <summary>Gets or sets the severity text shown in the tooltip when the check is not obsolete.</summary>
    public string? SeverityText
    {
        get => (string?)GetValue(SeverityTextProperty);
        set => SetValue(SeverityTextProperty, value);
    }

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
