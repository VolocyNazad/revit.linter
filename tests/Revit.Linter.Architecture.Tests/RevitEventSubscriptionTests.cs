using System.Text.RegularExpressions;

namespace Revit.Linter.Architecture.Tests;

/// <summary>
/// Guards the single owner of the Revit application event subscriptions.
/// </summary>
/// <remarks>
/// The host subscribes through <c>RevitApplicationEventSubscriptions</c> and publishes through
/// <c>IRevitEventSource</c>; a module that subscribes to Revit itself bypasses the suppression, the
/// rollback filter and the shutdown order. The allowed files below are the documented exceptions and are
/// recorded in <c>docs/architecture.md</c>.
/// </remarks>
public sealed class RevitEventSubscriptionTests
{
    private static readonly string RepositoryRoot = FindRepositoryRoot();

    // Revit event names that no add-in type shares with the source contracts, so a match is unambiguous.
    private static readonly Regex RevitEventSubscription = new(
        @"\.\s*(?<event>DocumentCreating|DocumentCreated|DocumentOpening|DocumentOpened|DocumentClosing|DocumentClosed|DocumentSavingAs|DocumentSaving|DocumentSavedAs|DocumentSaved|DocumentSynchronizingWithCentral|FamilyLoadedIntoDocument|ViewActivated|ThemeChanged|Idling|FailuresProcessing)\s*[+-]=",
        RegexOptions.CultureInvariant);

    // The only files that may handle a Revit application event directly.
    private static readonly string[] AllowedSubscriptionFiles =
    [
        "src/Revit.Linter/Infrastructure/Services/RevitApplicationEvents.cs",
        "src/Revit.Linter/Infrastructure/Services/RevitIdlingScheduler.cs",
        "src/Revit.Linter.PreviewFeaturesPresenter/Services/BatchCheckRunner.cs",
    ];

    [Fact]
    public void RevitApplicationEvents_AreSubscribedOnlyByTheHostAdapter()
    {
        var failures = new List<string>();
        foreach (string file in SourceFiles())
        {
            string relative = RelativePath(file);
            if (AllowedSubscriptionFiles.Contains(relative, StringComparer.Ordinal)) continue;

            Match match = RevitEventSubscription.Match(File.ReadAllText(file));
            if (!match.Success) continue;

            failures.Add(
                $"{relative} subscribes to the Revit '{match.Groups["event"].Value}' event. "
                + "Consume IRevitEventSource instead, or add the file to the allowed list with a decision "
                + "recorded in docs/architecture.md.");
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void DocumentChanged_IsNeverHandledOutsideTheHost()
    {
        // DocumentChanged is also the name of the add-in's own source event, so the guard looks for the
        // Revit types a real subscription needs instead of the event name.
        var failures = new List<string>();
        foreach (string file in SourceFiles())
        {
            string relative = RelativePath(file);
            if (IsHostFile(relative)) continue;

            string[] lines = File.ReadAllLines(file);
            for (int index = 0; index < lines.Length; index++)
            {
                string line = lines[index];
                if (!line.Contains("+=", StringComparison.Ordinal) && !line.Contains("-=", StringComparison.Ordinal))
                    continue;
                if (!line.Contains("ControlledApplication", StringComparison.Ordinal)
                    && !line.Contains("DocumentChangedEventArgs", StringComparison.Ordinal))
                    continue;

                failures.Add(
                    $"{relative}:{index + 1} subscribes to a Revit document event. "
                    + "The host owns that subscription and publishes IRevitEventSource.");
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static bool IsHostFile(string relative) =>
        relative.StartsWith("src/Revit.Linter/", StringComparison.Ordinal);

    private static IEnumerable<string> SourceFiles()
    {
        string sourceRoot = Path.Combine(RepositoryRoot, "src");
        return Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(file => !IsBuildOutput(file));
    }

    private static bool IsBuildOutput(string file) =>
        RelativePath(file).Contains("/bin/", StringComparison.Ordinal)
        || RelativePath(file).Contains("/obj/", StringComparison.Ordinal);

    private static string RelativePath(string file)
    {
        string separator = Path.DirectorySeparatorChar.ToString();
        string root = RepositoryRoot.EndsWith(separator, StringComparison.Ordinal)
            ? RepositoryRoot
            : RepositoryRoot + separator;
        string relative = file.StartsWith(root, StringComparison.OrdinalIgnoreCase)
            ? file.Substring(root.Length)
            : file;
        return relative.Replace('\\', '/');
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Revit.Linter.slnx")))
                return directory.FullName;

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            "The repository root was not found above the test output directory.");
    }
}
