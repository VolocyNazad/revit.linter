using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.ConfigurationPath.Services;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggerConfiguration.Parsing;
using Revit.Linter.DiagnosticTriggerConfiguration.Validation;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.DiagnosticTriggers.Services;
using Revit.Linter.Languages.Factories;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerConfigurationServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), nameof(TriggerConfigurationServiceTests), Guid.NewGuid().ToString("N"));

    public TriggerConfigurationServiceTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
            // Best effort cleanup of a test directory.
        }
    }

    [Fact]
    public void Resolver_merges_defaults_and_trigger_overrides()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            defaults:
              checks: ["all"]
              askBeforeRun: false
              snooze: "15m"
              report:
                - type: local
                  format: html
                  path: "%DOCUMENTS%/reports/{doc}.html"
            triggers:
              - name: "After sync"
                when:
                  mode: all
                  sources:
                    - type: documentSynchronized
                checks: ["DOC*", "#Parameters"]
                askBeforeRun: true
                snooze: "10m"
                document: "!property('IsFamilyDocument')"
                reportMode: append
                report:
                  - type: local
                    format: json
                    path: "%DOCUMENTS%/reports/{doc}.json"
              - name: "Disabled"
                isActive: false
                when:
                  sources:
                    - type: documentSaved
            """)!;

        ResolvedTrigger resolved = Assert.Single(TriggerConfigurationResolver.ResolveAll(file));

        Assert.Equal("After sync", resolved.Name);
        TriggerCondition all = Assert.IsType<TriggerCondition>(resolved.When);
        Assert.Equal("documentSynchronized", Assert.Single(all.All!).Type);
        Assert.Equal(["DOC*", "#Parameters"], resolved.Checks);
        Assert.Equal("!property('IsFamilyDocument')", resolved.DocumentFormula);
        Assert.True(resolved.AskBeforeRun);
        Assert.Equal(TimeSpan.FromMinutes(10), resolved.Snooze);
        Assert.Equal(2, resolved.Report.Count);
        Assert.Equal("html", resolved.Report[0].Format);
        Assert.Equal("json", resolved.Report[1].Format);
    }

    [Fact]
    public void Resolver_inherits_missed_until_from_defaults_and_allows_a_trigger_override()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            defaults:
              when:
                sources:
                  - type: time
                    timeOfDay: "18:00"
                    runMissed: true
                    missedUntil: "20:00"
              report:
                - type: local
                  format: html
                  path: "%DOCUMENTS%/reports/{doc}.html"
            triggers:
              - name: "Inherited"
              - name: "Overridden"
                when:
                  sources:
                    - type: time
                      timeOfDay: "19:00"
                      runMissed: true
                      missedUntil: "21:00"
            """)!;

        IReadOnlyList<ResolvedTrigger> triggers = TriggerConfigurationResolver.ResolveAll(file);

        Assert.Equal(["Inherited", "Overridden"], triggers.Select(trigger => trigger.Name));
        Assert.Equal("20:00", triggers[0].When.Any![0].MissedUntil);
        Assert.Equal("21:00", triggers[1].When.Any![0].MissedUntil);
    }

    [Fact]
    public void Resolver_replaces_the_default_report_unless_append_is_selected()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            defaults:
              report:
                - type: local
                  format: html
                  path: "%DOCUMENTS%/default.html"
            triggers:
              - name: "Replace"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    format: json
                    path: "%DOCUMENTS%/own.json"
            """)!;

        ResolvedTrigger resolved = Assert.Single(TriggerConfigurationResolver.ResolveAll(file));
        TriggerReportDestination destination = Assert.Single(resolved.Report);
        Assert.Equal("%DOCUMENTS%/own.json", destination.Path);
    }

    [Fact]
    public void Resolver_skips_a_trigger_without_sources_or_report()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "No sources"
                when:
                  sources: []
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
              - name: "No report"
                when:
                  sources:
                    - type: documentSaved
              - name: "Valid"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """)!;

        List<TriggerLoadProblem> warnings = [];
        IReadOnlyList<ResolvedTrigger> triggers = TriggerConfigurationResolver.ResolveAll(file, warnings);

        Assert.Equal("Valid", Assert.Single(triggers).Name);
        Assert.Equal(2, warnings.Count);
        Assert.Contains(warnings, warning => warning.Message.Contains("no sources"));
        Assert.Contains(warnings, warning => warning.Message.Contains("no report destinations"));
        Assert.Contains(warnings, warning => warning.Code == TriggerProblemCode.SkippedNoSources);
        Assert.Contains(warnings, warning => warning.Code == TriggerProblemCode.SkippedNoReportDestinations);
    }

    [Fact]
    public void Resolver_ignores_removed_prompt_button_flags_in_existing_files()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            defaults:
              allowLater: false
              allowSkip: false
              report:
                - type: local
                  path: "%DOCUMENTS%/{doc}.html"
            triggers:
              - name: "Existing"
                allowLater: true
                allowSkip: true
                when:
                  sources:
                    - type: documentSaved
            """)!;

        ResolvedTrigger resolved = Assert.Single(TriggerConfigurationResolver.ResolveAll(file));

        Assert.Equal("Existing", resolved.Name);
    }

    [Fact]
    public void Resolver_keeps_a_nested_tree_and_warns_about_an_impossible_nested_all()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            defaults:
              report:
                - type: local
                  path: "%DOCUMENTS%/{doc}.html"
            triggers:
              - name: "Nested"
                when:
                  any:
                    - type: documentSaved
                    - all:
                        - type: documentSynchronized
                        - type: documentClosing
            """)!;

        List<TriggerLoadProblem> warnings = [];
        IReadOnlyList<ResolvedTrigger> triggers = TriggerConfigurationResolver.ResolveAll(file, warnings);

        ResolvedTrigger trigger = Assert.Single(triggers);
        Assert.Equal(2, trigger.When.Any!.Count);
        Assert.Equal("documentSaved", trigger.When.Any[0].Type);
        Assert.Equal(2, trigger.When.Any[1].All!.Count);
        Assert.Contains(warnings, warning => warning.Message.Contains("cannot fire"));
        Assert.Contains(warnings, warning => warning.Code == TriggerProblemCode.SkippedImpossibleAll);
    }

    [Fact]
    public void Resolver_skips_a_trigger_disabled_by_defaults_and_warns_about_impossible_all()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            defaults:
              isActive: false
              report:
                - type: local
                  path: "%DOCUMENTS%/{doc}.html"
            triggers:
              - name: "Disabled by defaults"
                when:
                  sources:
                    - type: documentSaved
              - name: "Impossible all"
                isActive: true
                when:
                  mode: all
                  sources:
                    - type: documentSaved
                    - type: documentSynchronized
            """)!;

        List<TriggerLoadProblem> warnings = [];
        IReadOnlyList<ResolvedTrigger> triggers = TriggerConfigurationResolver.ResolveAll(file, warnings);

        ResolvedTrigger trigger = Assert.Single(triggers);
        Assert.Equal("Impossible all", trigger.Name);
        Assert.Contains(warnings, warning => warning.Message.Contains("cannot fire"));
        Assert.Contains(warnings, warning => warning.Code == TriggerProblemCode.SkippedImpossibleAll);
    }

    [Fact]
    public void Configured_triggers_combine_the_user_file_and_the_installed_example()
    {
        string documents = Path.Combine(_directory, "documents");
        ConfigurationPaths paths = new(2050, documents);
        Directory.CreateDirectory(paths.Directory);
        Directory.CreateDirectory(Path.GetDirectoryName(paths.ExampleTriggersConfigPath)!);
        File.WriteAllText(paths.TriggersConfigPath, """
            version: 1
            triggers:
              - name: "User"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """);
        File.WriteAllText(paths.ExampleTriggersConfigPath, """
            version: 1
            triggers:
              - name: "Example"
                isActive: false
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """);
        var factory = new DocumentFilterFactory(
            NullLogger<DocumentFilterFactory>.Instance,
            new NoOpFormulaNotifier());
        using TriggerConfigurationService service = new(
            paths, factory, NullLogger<TriggerConfigurationService>.Instance);

        IReadOnlyList<ResolvedTrigger> triggers = service.GetConfiguredTriggers();

        Assert.Equal(["User", "Example"], triggers.Select(trigger => trigger.Name));
        Assert.False(triggers.Single(trigger => trigger.Name == "Example").IsActive);
    }

    [Fact]
    public void Missing_file_means_no_triggers()
    {
        using TriggerConfigurationService service = CreateService(Path.Combine(_directory, "missing.yaml"));

        Assert.Empty(service.GetTriggers());
        Assert.Null(service.CurrentProblems);
    }

    [Fact]
    public void Invalid_file_reports_the_problem_without_loading_triggers()
    {
        string path = Path.Combine(_directory, "triggers.config.yaml");
        File.WriteAllText(path, "version: 1\ntriggers: [\n");
        using TriggerConfigurationService service = CreateService(path);
        ITriggerConfigurationProblemSource problems = service;
        int changes = 0;
        string? published = null;
        IReadOnlyList<TriggerLoadProblem> publishedDetails = [];
        problems.Changed += (_, args) =>
        {
            changes++;
            published = args.CurrentProblems;
            publishedDetails = args.Problems;
        };

        Assert.Empty(service.GetTriggers());
        Assert.NotNull(service.CurrentProblems);
        Assert.Equal(1, changes);
        Assert.Equal(service.CurrentProblems, published);
        Assert.Equal(service.CurrentProblemDetails, publishedDetails);
        Assert.Contains(service.CurrentProblemDetails, problem => problem.Code == TriggerProblemCode.InvalidYaml);
    }

    [Fact]
    public async Task Configured_triggers_snapshot_survives_a_file_error_and_refreshes_after_the_fix()
    {
        string path = Path.Combine(_directory, "snapshot", "triggers.config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
#pragma warning disable S6966 // Asynchronous file APIs are unavailable in .NET Framework 4.8.
        File.WriteAllText(path, """
            version: 1
            triggers:
              - name: "Active"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
              - name: "Inactive"
                isActive: false
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """);
        using TriggerConfigurationService service = CreateService(path);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        Assert.Equal(
            ["Active", "Inactive"],
            service.GetConfiguredTriggers().Select(trigger => trigger.Name));

        File.WriteAllText(path, "version: 1\ntriggers: [\n");
#pragma warning restore S6966
        await WaitUntilAsync(
            () =>
            {
                _ = service.GetConfiguredTriggers();
                return service.CurrentProblems is not null;
            },
            cancellationToken);

        Assert.Equal(
            ["Active", "Inactive"],
            service.GetConfiguredTriggers().Select(trigger => trigger.Name));
        Assert.Contains(service.CurrentProblemDetails, problem => problem.Code == TriggerProblemCode.InvalidYaml);

#pragma warning disable S6966 // Asynchronous file APIs are unavailable in .NET Framework 4.8.
        File.WriteAllText(path, """
            version: 1
            triggers:
              - name: "Fixed"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
              - name: "FixedInactive"
                isActive: false
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """);
#pragma warning restore S6966
        await WaitUntilAsync(
            () =>
            {
                string[] names = [.. service.GetConfiguredTriggers().Select(trigger => trigger.Name)];
                return service.CurrentProblems is null
                    && names.SequenceEqual(["Fixed", "FixedInactive"]);
            },
            cancellationToken);

        Assert.Empty(service.CurrentProblemDetails);
    }

    [Fact]
    public async Task Writing_trigger_file_raises_one_external_change_notification()
    {
        string path = Path.Combine(_directory, "watched", "triggers.config.yaml");
        using TriggerConfigurationService service = CreateService(path);
        int external = 0;
        service.ExternallyChanged += (_, _) => Interlocked.Increment(ref external);

#pragma warning disable S6966 // Asynchronous file APIs are unavailable in .NET Framework 4.8.
        File.WriteAllText(path, "version: 1\ntriggers: []\n");
#pragma warning restore S6966
        await Task.Delay(900, TestContext.Current.CancellationToken);

        Assert.Equal(1, Volatile.Read(ref external));
    }

    [Fact]
    public async Task Own_trigger_write_does_not_raise_external_notification()
    {
        string path = Path.Combine(_directory, "own-write", "triggers.config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
#pragma warning disable S6966 // Asynchronous file APIs are unavailable in .NET Framework 4.8.
        File.WriteAllText(path, """
            version: 1
            triggers:
              - name: "Toggle"
                isActive: false
                when:
                  sources:
                    - type: documentSaved
            """);
#pragma warning restore S6966
        using TriggerConfigurationService service = CreateService(path);
        int changed = 0;
        int external = 0;
        service.Changed += (_, _) => Interlocked.Increment(ref changed);
        service.ExternallyChanged += (_, _) => Interlocked.Increment(ref external);

        service.SetTriggerActive("Toggle", isActive: true);
        await Task.Delay(900, TestContext.Current.CancellationToken);

        Assert.Equal(1, Volatile.Read(ref changed));
        Assert.Equal(0, Volatile.Read(ref external));
#pragma warning disable S6966 // Asynchronous file APIs are unavailable in .NET Framework 4.8.
        Assert.Contains("isActive: true", File.ReadAllText(path), StringComparison.Ordinal);
#pragma warning restore S6966
    }

    [Fact]
    public async Task External_trigger_write_right_after_own_write_is_still_reported()
    {
        string path = Path.Combine(_directory, "own-then-external", "triggers.config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
#pragma warning disable S6966 // Asynchronous file APIs are unavailable in .NET Framework 4.8.
        File.WriteAllText(path, """
            version: 1
            triggers:
              - name: "Toggle"
                isActive: false
                when:
                  sources:
                    - type: documentSaved
            """);
#pragma warning restore S6966
        using TriggerConfigurationService service = CreateService(path);
        int external = 0;
        service.ExternallyChanged += (_, _) => Interlocked.Increment(ref external);

        service.SetTriggerActive("Toggle", isActive: true);

#pragma warning disable S6966 // Asynchronous file APIs are unavailable in .NET Framework 4.8.
        File.WriteAllText(path, File.ReadAllText(path).Replace("isActive: true", "isActive: false"));
#pragma warning restore S6966
        await Task.Delay(900, TestContext.Current.CancellationToken);

        Assert.Equal(1, Volatile.Read(ref external));
#pragma warning disable S6966 // Asynchronous file APIs are unavailable in .NET Framework 4.8.
        Assert.Contains("isActive: false", File.ReadAllText(path), StringComparison.Ordinal);
#pragma warning restore S6966
    }

    [Fact]
    public void Delete_trigger_edits_the_file_and_raises_changed()
    {
        string path = Path.Combine(_directory, "delete", "triggers.config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """
            # keep this comment
            version: 1
            triggers:
              - name: "Remove"
                isActive: false
                when:
                  sources:
                    - type: documentSaved
              - name: "Keep"
                isActive: false
                when:
                  sources:
                    - type: documentSynchronized
            """);
        using TriggerConfigurationService service = CreateService(path);
        int changes = 0;
        service.Changed += (_, _) => changes++;

        service.DeleteTrigger("Remove");

        Assert.Equal(1, changes);
        string updated = File.ReadAllText(path);
        Assert.Contains("# keep this comment", updated, StringComparison.Ordinal);
        Assert.DoesNotContain("Remove", updated, StringComparison.Ordinal);
        Assert.Contains("Keep", updated, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(() => service.DeleteTrigger("Missing"));
    }

    private static async Task WaitUntilAsync(Func<bool> condition, CancellationToken cancellationToken)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow >= deadline) Assert.Fail("The trigger configuration did not reload in time.");
            await Task.Delay(50, cancellationToken);
        }
    }

    private static TriggerConfigurationService CreateService(string path)
    {
        var factory = new DocumentFilterFactory(
            NullLogger<DocumentFilterFactory>.Instance,
            new NoOpFormulaNotifier());
        return new TriggerConfigurationService(path, factory, NullLogger<TriggerConfigurationService>.Instance);
    }

    private sealed class NoOpFormulaNotifier : IFormulaCompilationNotifier
    {
        public void Notify()
        {
        }
    }
}
