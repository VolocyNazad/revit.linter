using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;
using System.IO;

namespace Revit.Linter.PreviewFeaturesPresenter.Services;

/// <summary>Decides which selected files the batch check opens and which it leaves to the user.</summary>
/// <remarks>
/// Revit opens a document that is already open once more, so checking such a file would run against a
/// second copy of the same family and could surprise the user who is editing it. Revit also refuses to have
/// two documents with the same name open at once, so a file whose name matches an open document is skipped
/// before the open fails. A file that is not a family is refused before Revit tries to open it, because the
/// batch check accepts families only.
/// </remarks>
internal static class BatchCheckPlan
{
    /// <summary>The extension of the family documents the batch check accepts.</summary>
    internal const string FamilyExtension = ".rfa";

    /// <summary>Builds the plan for the selected files.</summary>
    /// <param name="filePaths">The files the user selected, in the order they should be checked.</param>
    /// <param name="openDocuments">
    /// The documents that are open in Revit now, with their paths and titles. A document without a path is
    /// still listed, because its title can stand in the way of opening the selected file.
    /// </param>
    /// <returns>One entry per distinct file, in the selected order.</returns>
    public static IReadOnlyList<BatchCheckFilePlan> Create(
        IEnumerable<string> filePaths, IEnumerable<(string PathName, string Title)> openDocuments)
    {
        (string PathName, string Title)[] documents = [.. openDocuments];
        var openPaths = new HashSet<string>(
            documents.Select(document => Normalize(document.PathName)).Where(path => path.Length > 0),
            StringComparer.OrdinalIgnoreCase);
        var openNames = new HashSet<string>(
            documents.Select(document => NormalizeName(document.Title)).Where(name => name.Length > 0),
            StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var plan = new List<BatchCheckFilePlan>();

        foreach (string filePath in filePaths)
        {
            string path = Normalize(filePath);
            if (path.Length == 0 || !seen.Add(path)) continue;

            BatchCheckSkipReason reason = GetSkipReason(path, openPaths, openNames);
            plan.Add(new BatchCheckFilePlan(path, reason));
        }

        return plan;
    }

    private static BatchCheckSkipReason GetSkipReason(
        string path, HashSet<string> openPaths, HashSet<string> openNames)
    {
        if (!string.Equals(Path.GetExtension(path), FamilyExtension, StringComparison.OrdinalIgnoreCase))
            return BatchCheckSkipReason.NotFamilyDocument;
        if (openPaths.Contains(path)) return BatchCheckSkipReason.AlreadyOpen;

        string name = Path.GetFileNameWithoutExtension(path);
        return name.Length > 0 && openNames.Contains(name)
            ? BatchCheckSkipReason.SameNameOpen
            : BatchCheckSkipReason.None;
    }

    private static string Normalize(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return string.Empty;

        try
        {
            return Path.GetFullPath(path.Trim());
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return path.Trim();
        }
    }

    // Revit compares document titles, which carry no extension; a title that still has one is reduced to the
    // name so the selected file name matches it.
    private static string NormalizeName(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) return string.Empty;

        try
        {
            return Path.GetFileNameWithoutExtension(title.Trim());
        }
        catch (ArgumentException)
        {
            return title.Trim();
        }
    }
}
