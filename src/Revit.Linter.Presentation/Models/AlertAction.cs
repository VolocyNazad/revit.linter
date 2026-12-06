namespace Revit.Linter.Presentation.Models;

/// <summary>Describes one button of an inline alert.</summary>
/// <param name="Text">The text of the button.</param>
/// <param name="Work">
/// The work the button runs; the alert is removed before it runs. <see langword="null"/> hides the alert and
/// keeps whatever state the caller already has.
/// </param>
public sealed record AlertAction(string Text, Action? Work = null);
