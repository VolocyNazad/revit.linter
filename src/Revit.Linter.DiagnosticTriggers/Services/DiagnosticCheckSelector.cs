using System.Text;
using System.Text.RegularExpressions;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Selects checks by code, wildcard mask, tag or <c>all</c>.</summary>
internal sealed class DiagnosticCheckSelector(List<string> entries)
{

    /// <summary>Gets whether the selector runs every enabled check.</summary>
    public bool IsAll => entries.Count == 0 || entries.Any(entry => string.Equals(entry, "all", StringComparison.OrdinalIgnoreCase));

    /// <summary>Creates a selector from configured entries.</summary>
    /// <param name="entries">The configured entries, or <see langword="null"/> to run every enabled check.</param>
    public static DiagnosticCheckSelector Create(IEnumerable<string>? entries) =>
        new(entries?.Select(entry => entry.Trim()).Where(entry => entry.Length > 0).ToList() ?? []);

    /// <summary>Resolves the selected checks against the registered checks.</summary>
    /// <param name="candidates">The registered checks of the current catalog snapshot.</param>
    /// <param name="previewModeEnabled">Whether preview checks may run.</param>
    public DiagnosticCheckSelection Select(
        IReadOnlyList<DiagnosticCheckCandidate> candidates,
        bool previewModeEnabled)
    {
        if (IsAll) return new DiagnosticCheckSelection(null, []);

        HashSet<string> included = new(StringComparer.OrdinalIgnoreCase);
        List<string> warnings = [];
        HashSet<string> reportedSkipped = new(StringComparer.OrdinalIgnoreCase);

        foreach (string entry in entries)
        {
            bool isTag = entry.StartsWith("#", StringComparison.Ordinal);
            string pattern = isTag ? entry.Substring(1) : entry;
            Regex? mask = !isTag && (entry.IndexOf('*') >= 0 || entry.IndexOf('?') >= 0)
                ? CreateMask(entry)
                : null;
            bool matchedAny = false;

            foreach (DiagnosticCheckCandidate candidate in candidates)
            {
                bool matches;
                if (isTag)
                    matches = candidate.Tags.Any(tag => string.Equals(tag, pattern, StringComparison.OrdinalIgnoreCase));
                else if (mask is not null)
                    matches = mask.IsMatch(candidate.Code);
                else
                    matches = string.Equals(candidate.Code, entry, StringComparison.OrdinalIgnoreCase);
                if (!matches) continue;

                matchedAny = true;
                if (candidate.IsEnabled && (!candidate.IsPreview || previewModeEnabled))
                {
                    included.Add(candidate.Code);
                }
                else if (reportedSkipped.Add(candidate.Code))
                {
                    warnings.Add(candidate.IsPreview && !previewModeEnabled
                        ? $"check '{candidate.Code}' was skipped because the preview mode is off"
                        : $"check '{candidate.Code}' was skipped because it is disabled or hidden");
                }
            }

            if (!matchedAny)
                warnings.Add($"check selector '{entry}' matches no registered check");
        }

        return new DiagnosticCheckSelection(included, warnings);
    }

    private static Regex CreateMask(string pattern)
    {
        StringBuilder expression = new("^");
        foreach (char character in pattern)
        {
            expression.Append(character switch
            {
                '*' => ".*",
                '?' => ".",
                _ => Regex.Escape(character.ToString()),
            });
        }

        expression.Append('$');
        return new Regex(expression.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    }
}
