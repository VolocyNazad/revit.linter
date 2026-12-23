namespace Revit.Linter.Core.Abstractions.Models;

/// <summary>Describes one observed document lifecycle event.</summary>
/// <param name="Type">The kind of event.</param>
/// <param name="DocumentTitle">The title of the document the event belongs to.</param>
/// <param name="OccurredAt">The moment the host observed the event.</param>
public sealed record DocumentLifecycleOccurrence(
    DocumentLifecycleOccurrenceType Type,
    string DocumentTitle,
    DateTimeOffset OccurredAt);
