namespace Revit.Linter.DocumentDiagnostics.Diagnostics.StartingViewNotSet;

/// <summary>Lets the user pick the view Revit opens when the document starts.</summary>
internal sealed class ChooseStartingViewFix
    : IDocumentFix, IDocumentFixViewChoice, IDocumentFixAvailability
{
    public DocumentDiagnosticId Identity => DocumentDiagnosticIdCollector.StartingViewNotSet;

    public string Value => DocumentDiagnosticLocalizations.GetString("chooseStartingView_fix");

    public string ChoiceMessage => DocumentDiagnosticLocalizations.GetString("chooseStartingView_message");

    public string ChoiceSelectLabel => DocumentDiagnosticLocalizations.GetString("chooseStartingView_selectLabel");

    public string ChoiceButtonText => DocumentDiagnosticLocalizations.GetString("chooseStartingView_button");

    // The report always calls the choice overload for this fix; a fix without a chosen view
    // changes nothing.
    bool IDocumentFix.Execute(Document targetDocument) => false;

    public bool IsAvailable(Document targetDocument) => GetViewIds(targetDocument).Count > 0;

    public IReadOnlyList<ElementId> GetViewIds(Document targetDocument)
    {
        StartingViewSettings settings = StartingViewSettings.GetStartingViewSettings(targetDocument);
        return DocumentViewChoice.GetAcceptedViewIds(targetDocument, settings.IsAcceptableStartingView);
    }

    public bool Execute(Document targetDocument, ElementId viewId)
    {
        StartingViewSettings settings = StartingViewSettings.GetStartingViewSettings(targetDocument);
        if (!settings.IsAcceptableStartingView(viewId)) return false;
        settings.ViewId = viewId;
        return true;
    }
}
