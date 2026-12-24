using Autodesk.Revit.ApplicationServices;
using Revit.Context.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Services;

namespace Revit.Linter.Infrastructure.Services;

/// <summary>Provides active and open documents through the Revit context.</summary>
internal sealed class DocumentProvider(IRevitContext revitContext) : IDocumentProvider
{
    /// <inheritdoc />
    public Document? ActiveDocument => revitContext.ActiveDocument;

    /// <inheritdoc />
    public Document? FindDocument(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) return null;

        Application? application = revitContext.Application;
        if (application is null) return null;

        foreach (Document document in application.Documents.Cast<Document>())
        {
            if (document.IsValidObject
                && string.Equals(document.Title, title, StringComparison.Ordinal))
                return document;
        }

        return null;
    }
}
