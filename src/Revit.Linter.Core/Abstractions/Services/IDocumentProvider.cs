using Autodesk.Revit.DB;

namespace Revit.Linter.Core.Abstractions.Services;

/// <summary>Provides the active document and finds open documents by their current title.</summary>
public interface IDocumentProvider
{
    /// <summary>Gets the active document, or <see langword="null"/> when no document is open.</summary>
    Document? ActiveDocument { get; }

    /// <summary>Finds an open document by its current title.</summary>
    /// <param name="title">The document title published with a lifecycle event.</param>
    /// <returns>The open document with that title, or <see langword="null"/> when no such document is open.</returns>
    Document? FindDocument(string title);
}
