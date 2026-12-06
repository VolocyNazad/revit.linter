using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Revit.Context.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.ElementChangesMonitor.Abstractions.Services;
using Revit.Linter.ElementChangesProvider.Abstractions.Services;

namespace Revit.Linter.ElementChangesMonitor.Services;

internal sealed class ElementChangesMonitor(
    IRevitContext revitContext,
    IElementChangesSender elementChangesSender) : IElementChangesMonitor
{
    private ControlledApplication? _application;

    public bool Run()
    {
        if (_application is not null) return false;

        _application = revitContext.ControlledApplication!;
        _application.DocumentChanged += Application_DocumentChanged;
        return true;
    }

    public bool Stop()
    {
        if (_application is null) return false;

        _application.DocumentChanged -= Application_DocumentChanged;
        _application = null;
        return true;
    }

    private void Application_DocumentChanged(object? sender, DocumentChangedEventArgs args)
    {
        // A rolled-back transaction leaves the document as it was. Diagnostics that probe the model
        // and roll the change back raise this event too, and treating it as an edit would refresh
        // their findings and start them again.
        if (args.Operation is UndoOperation.TransactionRolledBack or UndoOperation.TransactionGroupRolledBack)
            return;

        // A probe commits a change only to make Revit validate it, then reverts the whole change
        // with a group rollback. The commit itself is not a model change.
        if (args.GetTransactionNames().Contains(DiagnosticProbeTransaction.Name))
            return;

        ICollection<ElementId> created = args.GetAddedElementIds();
        ICollection<ElementId> modified = args.GetModifiedElementIds();
        ICollection<ElementId> deleted = args.GetDeletedElementIds();
        if (created.Count == 0 && modified.Count == 0 && deleted.Count == 0) return;

        elementChangesSender.Send(new(args.GetDocument(), created, modified, deleted, args.Operation));
    }
}
