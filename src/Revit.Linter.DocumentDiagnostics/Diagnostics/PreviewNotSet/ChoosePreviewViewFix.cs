namespace Revit.Linter.DocumentDiagnostics.Diagnostics.PreviewNotSet;

/// <summary>Lets the user pick the view Revit uses to generate the document preview.</summary>
internal sealed class ChoosePreviewViewFix
    : IDocumentFix, IDocumentFixViewChoice, IDocumentFixAvailability
{
    public DocumentDiagnosticId Identity => DocumentDiagnosticIdCollector.PreviewNotSet;

    public string Value => DocumentDiagnosticLocalizations.GetString("choosePreviewView_fix");

    public string ChoiceMessage => DocumentDiagnosticLocalizations.GetString("choosePreviewView_message");

    public string ChoiceSelectLabel => DocumentDiagnosticLocalizations.GetString("choosePreviewView_selectLabel");

    public string ChoiceButtonText => DocumentDiagnosticLocalizations.GetString("choosePreviewView_button");

    // The report always calls the choice overload for this fix; a fix without a chosen view
    // changes nothing.
    bool IDocumentFix.Execute(Document targetDocument) => false;

    public bool IsAvailable(Document targetDocument) => GetViewIds(targetDocument).Count > 0;

    public IReadOnlyList<ElementId> GetViewIds(Document targetDocument)
    {
        using DocumentPreviewSettings settings = targetDocument.GetDocumentPreviewSettings();
        return DocumentViewChoice.GetAcceptedViewIds(targetDocument, settings.IsViewIdValidForPreview);
    }

    public bool Execute(Document targetDocument, ElementId viewId)
    {
        using DocumentPreviewSettings settings = targetDocument.GetDocumentPreviewSettings();
        if (!settings.IsViewIdValidForPreview(viewId)) return false;
        settings.PreviewViewId = viewId;
        return true;
    }
}
