using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;
using System.IO;

namespace Revit.Linter.PreviewFeaturesPresenter.Services;

/// <summary>Decides which selected files the batch check opens and which it leaves to the user.</summary>
/// <remarks>
/// Revit opens a document that is already open once more, so checking such a file would run against a
/// second copy of the same family and could surprise the user who is editing it. A file that is not a
/// family is refused before Revit tries to open it, because the batch check accepts families only.
/// </remarks>
internal static class BatchCheckPlan
{
    /// <summary>The extension of the family documents the batch check accepts.</summary>
    internal const string FamilyExtension = ".rfa";

    /// <summary>Builds the plan for the selected files.</summary>
    /// <param name="filePaths">The files the user selected, in the order they should be checked.</param>
    /// <param name="openPaths">The paths of the documents that are open in Revit now.</param>
    /// <returns>One entry per distinct file, in the selected order.</returns>
    public static IReadOnlyList<BatchCheckFilePlan> Create(
        IEnumerable<string> filePaths, IEnumerable<string> openPaths)
    {
        var open = new HashSet<string>(
            openPaths.Select(Normalize).Where(path => path.Length > 0),
            StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var plan = new List<BatchCheckFilePlan>();

        foreach (string filePath in filePaths)
        {
            string path = Normalize(filePath);
            if (path.Length == 0 || !seen.Add(path)) continue;

            BatchCheckSkipReason reason = GetSkipReason(path, open);
            plan.Add(new BatchCheckFilePlan(path, reason));
        }

        return plan;
    }

    private static BatchCheckSkipReason GetSkipReason(string path, HashSet<string> open)
    {
        if (!string.Equals(Path.GetExtension(path), FamilyExtension, StringComparison.OrdinalIgnoreCase))
            return BatchCheckSkipReason.NotFamilyDocument;

        return open.Contains(path) ? BatchCheckSkipReason.AlreadyOpen : BatchCheckSkipReason.None;
    }

    private static string Normalize(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return string.Empty;

        try
        {
            return Path.GetFullPath(filePath.Trim());
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return filePath.Trim();
        }
    }
}
