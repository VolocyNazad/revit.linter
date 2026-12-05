namespace Revit.Linter.TypeCatalogDiagnostics.Diagnostics.FamilyTypeCatalog;

/// <summary>The readable catalog and the text lines the fix rewrites.</summary>
/// <param name="Document">The family document that owns the catalog.</param>
/// <param name="Path">The catalog file path.</param>
/// <param name="Lines">The catalog text, one line per row.</param>
/// <param name="Catalog">The parsed catalog.</param>
internal sealed record FamilyTypeCatalogSource(
    Document Document,
    string Path,
    List<string> Lines,
    FamilyTypeCatalogFile Catalog)
{
    /// <summary>Reads the catalog a fix can rewrite, or returns <see langword="null"/>.</summary>
    /// <param name="targetElement">The element the fix was invoked for.</param>
    /// <returns>The catalog source, or <see langword="null"/> when the document or file is unsuitable.</returns>
    public static FamilyTypeCatalogSource? TryOpen(Element targetElement)
    {
        Document document = targetElement.Document;
        if (!document.IsFamilyDocument || targetElement.Id != document.OwnerFamily.Id) return null;
        if (FamilyTypeCatalogReader.ReadCatalogPath(document) is not { } path) return null;
        if (FamilyTypeCatalogReader.TryRead(document) is not { TypeNames.Count: > 0 } catalog) return null;

        List<string> lines;
        try
        {
            lines = File.ReadAllLines(path).ToList();
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }

        return new FamilyTypeCatalogSource(document, path, lines, catalog);
    }
}
