using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Infrastructure.Services;

namespace Revit.Linter.Tests;

/// <summary>
/// Verifies that the host event source publishes saves separately from the general interaction events.
/// </summary>
public sealed class RevitEventSourceTests
{
    [Fact]
    public void Saving_reaches_every_subscriber_with_the_document_title()
    {
        RevitEventSource source = new();
        List<string> titles = [];
        source.Saving += titles.Add;
        source.Saving += titles.Add;

        source.RaiseSaving("Project.rvt");

        Assert.Equal(["Project.rvt", "Project.rvt"], titles);
    }

    [Fact]
    public void Document_changed_reaches_every_subscriber_with_the_details()
    {
        RevitEventSource source = new();
        List<RevitDocumentChange> changes = [];
        source.DocumentChanged += changes.Add;
        RevitDocumentChange change = new("Project.rvt", true, ["Undo"], ["42"]);

        source.RaiseDocumentChanged(change);

        Assert.Single(changes);
        Assert.Same(change, changes[0]);
    }

    [Fact]
    public void Document_lifecycle_occurrence_reaches_every_subscriber()
    {
        RevitEventSource source = new();
        List<DocumentLifecycleOccurrence> occurrences = [];
        source.Occurred += occurrences.Add;
        source.Occurred += occurrences.Add;
        DocumentLifecycleOccurrence occurrence = new(
            DocumentLifecycleOccurrenceType.Saved, "Project.rvt", DateTimeOffset.Now);

        source.Raise(occurrence);

        Assert.Equal([occurrence, occurrence], occurrences);
    }
}
