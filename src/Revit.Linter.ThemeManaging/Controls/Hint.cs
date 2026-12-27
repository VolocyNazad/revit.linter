using VolocyNazad.Wpf.DependencyProperties;

namespace Revit.Linter.ThemeManaging.Controls;

/// <summary>
/// Attaches a hint to a text box: the text shown inside the box while it is empty.
/// </summary>
/// <remarks>
/// The hint is drawn by the text box templates of the shared theme resources; a text box with another
/// template ignores it.
/// </remarks>
[GenerateAttachedDependencyProperty<string>(
    "Text",
    IsNullable = true,
    XmlDocumentation = "Identifies the <c>Hint.Text</c> attached property.",
    GetterXmlDocumentation = """
        <summary>Gets the hint of a text box.</summary>
        <param name="element">The text box.</param>
        <returns>The hint, or <see langword="null"/> when none is set.</returns>
        """,
    SetterXmlDocumentation = """
        <summary>Sets the hint of a text box.</summary>
        <param name="element">The text box.</param>
        <param name="value">The hint, or <see langword="null"/> to show none.</param>
        """)]
public static partial class Hint
{
}
