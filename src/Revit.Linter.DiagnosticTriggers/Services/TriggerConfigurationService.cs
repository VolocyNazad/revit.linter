using Microsoft.Extensions.Logging;
using Revit.Linter.ConfigurationPath;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.Core.Abstractions;
using Revit.Linter.DiagnosticTriggerConfiguration;
using Revit.Linter.DiagnosticTriggerConfiguration.Editing;
using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggerConfiguration.Validation;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.Languages.Factories;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Loads, validates and compiles the triggers from <c>triggers.config.yaml</c>.</summary>
/// <remarks>
/// The file is watched for external changes. A malformed file, its invalid defaults or an invalid trigger
/// is logged and skipped without stopping the valid triggers; formula compilation uses the document
/// formula grammar at load time, so a trigger with a broken formula never fires. When a reload fails with a
/// file-level error, the previous valid trigger set stays active until the file is fixed.
/// </remarks>
internal sealed class TriggerConfigurationService : IDisposable, ITriggerConfigurationProblemSource, ITriggerList
{
    private const int WatcherDebounceMilliseconds = 300;
    private readonly string _path;
    private readonly string[] _paths;
    private readonly TriggerConfigurationFileState[] _fileStates;
    private readonly DocumentFilterFactory _documentFilterFactory;
    private readonly ITriggerClock _clock;
    private readonly ILogger<TriggerConfigurationService> _logger;
    private readonly ConfigurationFileChangeSource _changeSource;
    private readonly Timer _watcherTimer;
    private readonly Lock _sync = new();
    private readonly Lock _reloadSync = new();
    private readonly Dictionary<string, string?> _fileContents = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<CompiledTrigger> _triggers = [];
    private IReadOnlyList<ResolvedTrigger> _activeResolved = [];
    private IReadOnlyList<ResolvedTrigger> _configuredTriggers = [];
    private IReadOnlyList<TriggerLoadProblem> _loadProblemDetails = [];
    private IReadOnlyList<TriggerLoadProblem> _compileProblemDetails = [];
    private IReadOnlyList<TriggerLoadProblem> _currentProblemDetails = [];
    private string? _loadProblems;
    private string? _currentProblems;
    private int _changeVersion = 1;
    private int _loadedVersion;
    private int _compiledVersion;
    private bool _disposed;

    public TriggerConfigurationService(
        IConfigurationPaths paths,
        DocumentFilterFactory documentFilterFactory,
        ILogger<TriggerConfigurationService> logger)
        : this(
            [paths.TriggersConfigPath, paths.ExampleTriggersConfigPath],
            documentFilterFactory,
            new SystemTriggerClock(),
            logger)
    {
    }

    /// <summary>Creates the service for the paths, formula factory and time source resolved by the host.</summary>
    public TriggerConfigurationService(
        IConfigurationPaths paths,
        DocumentFilterFactory documentFilterFactory,
        ITriggerClock clock,
        ILogger<TriggerConfigurationService> logger)
        : this([paths.TriggersConfigPath, paths.ExampleTriggersConfigPath], documentFilterFactory, clock, logger)
    {
    }

    public TriggerConfigurationService(
        string path,
        DocumentFilterFactory documentFilterFactory,
        ILogger<TriggerConfigurationService> logger)
        : this(path, documentFilterFactory, new SystemTriggerClock(), logger)
    {
    }

    public TriggerConfigurationService(
        string path,
        DocumentFilterFactory documentFilterFactory,
        ITriggerClock clock,
        ILogger<TriggerConfigurationService> logger)
        : this([path], documentFilterFactory, clock, logger)
    {
    }

    private TriggerConfigurationService(
        IReadOnlyList<string> paths,
        DocumentFilterFactory documentFilterFactory,
        ITriggerClock clock,
        ILogger<TriggerConfigurationService> logger)
    {
        _paths = [.. paths.Distinct(StringComparer.OrdinalIgnoreCase)];
        _path = _paths[0];
        _fileStates = [.. _paths.Select(path => new TriggerConfigurationFileState(path))];
        _documentFilterFactory = documentFilterFactory;
        _clock = clock;
        _logger = logger;
        _changeSource = new ConfigurationFileChangeSource(_paths);
        _changeSource.OnChange(OnFileChanged);
        _watcherTimer = new Timer(OnWatcherTimerElapsed, null, Timeout.Infinite, Timeout.Infinite);
    }

    /// <summary>Occurs after the watched trigger configuration file changed.</summary>
    public event EventHandler? Changed;

    /// <inheritdoc />
    public event EventHandler? ExternallyChanged;

    /// <inheritdoc />
    public string? CurrentProblems
    {
        get
        {
            lock (_sync) return _currentProblems;
        }
    }

    event EventHandler<TriggerConfigurationProblemsChangedEventArgs>? ITriggerConfigurationProblemSource.Changed
    {
        add => ProblemChanged += value;
        remove => ProblemChanged -= value;
    }

    private event EventHandler<TriggerConfigurationProblemsChangedEventArgs>? ProblemChanged;

    /// <summary>Gets the structured problems of the current configuration.</summary>
    public IReadOnlyList<TriggerLoadProblem> CurrentProblemDetails
    {
        get
        {
            lock (_sync) return _currentProblemDetails;
        }
    }

    /// <summary>Gets the active triggers of the current configuration.</summary>
    public IReadOnlyList<CompiledTrigger> GetTriggers()
    {
        ReloadIfNeeded();
        EnsureCompiled();
        lock (_sync) return _triggers;
    }

    /// <inheritdoc />
    public IReadOnlyList<ResolvedTrigger> GetConfiguredTriggers()
    {
        ReloadIfNeeded();
        lock (_sync) return _configuredTriggers;
    }

    /// <inheritdoc />
    public void EnsureConfigurationFile()
    {
        if (File.Exists(_path)) return;
        string content = "version: 1" + Environment.NewLine + "triggers: []" + Environment.NewLine;
        ConfigurationFileWriter.WriteAtomically(_path, content);
        lock (_sync)
        {
            if (_disposed) return;
            _fileContents[_path] = content;
        }
    }

    /// <inheritdoc />
    public void SetTriggerActive(string triggerName, bool isActive) =>
        EditTrigger(triggerName, editor => editor.SetTriggerActive(triggerName, isActive));

    /// <inheritdoc />
    public void DeleteTrigger(string triggerName) =>
        EditTrigger(triggerName, editor => editor.RemoveTrigger(triggerName));

    private void EditTrigger(string triggerName, Func<TriggerConfigurationEditor, string> edit)
    {
        if (string.IsNullOrWhiteSpace(triggerName)) throw new ArgumentException("The trigger name is required.", nameof(triggerName));
        if (!TryFindTrigger(triggerName, out string path, out TriggerConfigurationEditor editor))
            throw new InvalidOperationException($"The trigger '{triggerName}' is not present in the configuration files.");

        string text = editor.Text;
        string updated = edit(editor);
        if (string.Equals(updated, text, StringComparison.Ordinal)) return;

        // The edited text must parse before it replaces the user's file.
        TriggerConfigurationEditor.Parse(updated);
        ConfigurationFileWriter.WriteAtomically(path, updated);
        lock (_sync)
        {
            if (_disposed) return;
            _changeVersion++;
        }

        ReloadIfNeeded();
        lock (_sync)
            if (_disposed) return;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
        }

        _watcherTimer.Dispose();
        _changeSource.Dispose();
    }

    private void OnFileChanged()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _watcherTimer.Change(WatcherDebounceMilliseconds, Timeout.Infinite);
        }
    }

    private void OnWatcherTimerElapsed(object? state)
    {
        lock (_sync)
        {
            if (_disposed) return;
            bool changed = false;
            foreach (string path in _paths)
            {
                _fileContents.TryGetValue(path, out string? storedContent);
                if (string.Equals(storedContent, ReadFileContent(path), StringComparison.Ordinal)) continue;
                changed = true;
                break;
            }
            if (!changed) return;
            _changeVersion++;
        }

        ReloadIfNeeded();
        lock (_sync)
            if (_disposed) return;
        Changed?.Invoke(this, EventArgs.Empty);
        ExternallyChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ReloadIfNeeded()
    {
        bool problemsChanged;
        string? currentProblems;
        IReadOnlyList<TriggerLoadProblem> currentProblemDetails;
        lock (_reloadSync)
        {
            int version;
            string? previousProblems;
            IReadOnlyList<TriggerLoadProblem> previousProblemDetails;
            lock (_sync)
            {
                if (_disposed || _loadedVersion >= _changeVersion) return;
                version = _changeVersion;
                previousProblems = _currentProblems;
                previousProblemDetails = _currentProblemDetails;
            }

            List<ResolvedTrigger> active = [];
            List<ResolvedTrigger> configured = [];
            List<TriggerLoadProblem> problemDetails = [];
            List<string> problemLines = [];
            Dictionary<string, string?> fileContents = new(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < _fileStates.Length; index++)
            {
                TriggerConfigurationFileState state = _fileStates[index];
                TriggerConfigurationRefresh refresh = state.Reload();
                LogProblems(refresh.Problems);
                active.AddRange(refresh.Triggers);
                configured.AddRange(refresh.ConfiguredTriggers);
                problemDetails.AddRange(refresh.Problems);
                string? stateProblems = state.CurrentProblems;
                if (stateProblems is not null && !string.IsNullOrWhiteSpace(stateProblems))
                    problemLines.Add(stateProblems);
                fileContents[_paths[index]] = ReadFileContent(_paths[index]);
            }

            string? loadProblems = problemLines.Count == 0 ? null : string.Join(Environment.NewLine, problemLines);
            lock (_sync)
            {
                _activeResolved = active;
                _configuredTriggers = configured;
                _loadProblems = loadProblems;
                _loadProblemDetails = problemDetails;
                // The previous active set is replaced, so problems found while compiling it no longer apply
                // until the new active set is compiled.
                _compileProblemDetails = [];
                currentProblems = CombineProblemsLocked();
                currentProblemDetails = [.. _loadProblemDetails, .. _compileProblemDetails];
                problemsChanged = !string.Equals(previousProblems, currentProblems, StringComparison.Ordinal)
                    || !ProblemsEqual(previousProblemDetails, currentProblemDetails);
                _currentProblems = currentProblems;
                _currentProblemDetails = currentProblemDetails;
                foreach (KeyValuePair<string, string?> entry in fileContents)
                    _fileContents[entry.Key] = entry.Value;
                if (version > _loadedVersion) _loadedVersion = version;
            }
        }

        if (problemsChanged)
        {
            ProblemChanged?.Invoke(
                this,
                new TriggerConfigurationProblemsChangedEventArgs(currentProblems, currentProblemDetails));
        }
    }

    private void EnsureCompiled()
    {
        bool problemsChanged = false;
        string? currentProblems = null;
        IReadOnlyList<TriggerLoadProblem> currentProblemDetails = [];
        lock (_reloadSync)
        {
            int version;
            List<ResolvedTrigger> active;
            lock (_sync)
            {
                if (_disposed || _compiledVersion >= _loadedVersion) return;
                version = _loadedVersion;
                active = [.. _activeResolved];
            }

            (IReadOnlyList<CompiledTrigger> compiled, IReadOnlyList<TriggerLoadProblem> compileProblems) =
                CompileTriggers(active);
            lock (_sync)
            {
                string? previousProblems = _currentProblems;
                IReadOnlyList<TriggerLoadProblem> previousProblemDetails = _currentProblemDetails;
                if (version >= _compiledVersion)
                {
                    _triggers = compiled;
                    _compiledVersion = version;
                    _compileProblemDetails = compileProblems;
                    currentProblems = CombineProblemsLocked();
                    currentProblemDetails = [.. _loadProblemDetails, .. _compileProblemDetails];
                    problemsChanged = !string.Equals(previousProblems, currentProblems, StringComparison.Ordinal)
                        || !ProblemsEqual(previousProblemDetails, currentProblemDetails);
                    _currentProblems = currentProblems;
                    _currentProblemDetails = currentProblemDetails;
                }
            }
        }

        if (problemsChanged)
        {
            ProblemChanged?.Invoke(
                this,
                new TriggerConfigurationProblemsChangedEventArgs(currentProblems, currentProblemDetails));
        }
    }

    private string? CombineProblemsLocked()
    {
        if (_compileProblemDetails.Count == 0) return _loadProblems;

        List<string> lines = [];
        string? loadProblems = _loadProblems;
        if (!string.IsNullOrWhiteSpace(loadProblems)) lines.Add(loadProblems ?? string.Empty);
        foreach (TriggerLoadProblem problem in _compileProblemDetails)
        {
            string message = problem.Message ?? string.Empty;
            lines.Add(problem.TriggerName is { } name
                ? $"{name}: {message}"
                : message);
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static bool ProblemsEqual(
        IReadOnlyList<TriggerLoadProblem> previous,
        IReadOnlyList<TriggerLoadProblem> current)
    {
        if (previous.Count != current.Count) return false;
        for (int index = 0; index < current.Count; index++)
        {
            TriggerLoadProblem left = previous[index];
            TriggerLoadProblem right = current[index];
            if (!string.Equals(left.TriggerName, right.TriggerName, StringComparison.Ordinal)
                || !string.Equals(left.Message, right.Message, StringComparison.Ordinal)
                || left.IsError != right.IsError
                || left.Code != right.Code)
                return false;
            IReadOnlyList<string> leftArgs = left.Arguments ?? [];
            IReadOnlyList<string> rightArgs = right.Arguments ?? [];
            if (!leftArgs.SequenceEqual(rightArgs, StringComparer.Ordinal)) return false;
        }

        return true;
    }

    private string? ReadFileContent(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Unable to read trigger configuration file '{Path}'", path);
            return null;
        }
    }

    private bool TryFindTrigger(
        string triggerName,
        out string path,
        out TriggerConfigurationEditor editor)
    {
        foreach (string candidatePath in _paths)
        {
            string? text = ReadFileContent(candidatePath);
            if (text is null) continue;
            TriggerConfigurationEditor candidateEditor = TriggerConfigurationEditor.Parse(text);
            if (!candidateEditor.ContainsTrigger(triggerName)) continue;
            path = candidatePath;
            editor = candidateEditor;
            return true;
        }

        path = string.Empty;
        editor = null!;
        return false;
    }

    private (IReadOnlyList<CompiledTrigger> Triggers, IReadOnlyList<TriggerLoadProblem> Problems) CompileTriggers(
        IReadOnlyList<ResolvedTrigger> resolvedTriggers)
    {
        List<CompiledTrigger> compiled = [];
        List<TriggerLoadProblem> problems = [];
        foreach (ResolvedTrigger resolved in resolvedTriggers)
        {
            CompiledTrigger? compiledTrigger = Compile(resolved, problems);
            if (compiledTrigger is not null) compiled.Add(compiledTrigger);
        }

        LogProblems(problems);
        _logger.LogInformation("Loaded {TriggerCount} active diagnostic triggers", compiled.Count);
        return (compiled, problems);
    }

    private void LogProblems(IReadOnlyList<TriggerLoadProblem> problems)
    {
        foreach (TriggerLoadProblem problem in problems)
        {
            if (problem.IsError && problem.Exception is { } exception)
                _logger.LogError(exception, "Trigger configuration problem: {Problem}", problem.Message);
            else if (problem.IsError)
                _logger.LogError("Trigger configuration problem: {Problem}", problem.Message);
            else
                _logger.LogWarning("Trigger configuration: {Problem}", problem.Message);
        }
    }

    private CompiledTrigger? Compile(ResolvedTrigger resolved, List<TriggerLoadProblem> problems)
    {
        Func<Autodesk.Revit.DB.Document, bool>? documentFilter = null;
        if (resolved.DocumentFormula is not null)
        {
            if (!_documentFilterFactory.TryValidateBoolean(resolved.DocumentFormula))
            {
                problems.Add(TriggerLoadProblem.Warning(
                    resolved.Name,
                    $"Trigger '{resolved.Name}' was skipped: its document formula cannot be compiled: {resolved.DocumentFormula}",
                    TriggerProblemCode.SkippedInvalidDocumentFormula,
                    [resolved.DocumentFormula]));
                return null;
            }

            documentFilter = _documentFilterFactory.CreateBoolean(resolved.DocumentFormula, false);
        }

        List<CompiledTriggerSource> sources = [];
        CompiledTriggerCondition? when = CompileCondition(resolved.When, resolved.Name, sources, problems);
        if (when is null) return null;

        List<CompiledTriggerReportDestination> report =
        [
            .. resolved.Report.Select(destination => new CompiledTriggerReportDestination(
                destination.Type is { } type && !string.IsNullOrWhiteSpace(type) ? type : "local",
                destination.Format,
                destination.Path,
                destination.Url)),
        ];

        return new CompiledTrigger(
            resolved.Name,
            resolved.Name,
            when,
            sources,
            documentFilter,
            DiagnosticCheckSelector.Create(resolved.Checks),
            resolved.AskBeforeRun,
            resolved.Snooze,
            report,
            TriggerTimeWindow.TryCreate(resolved.Window));
    }

    private CompiledTriggerCondition? CompileCondition(
        TriggerCondition condition,
        string triggerName,
        List<CompiledTriggerSource> sources,
        List<TriggerLoadProblem> problems)
    {
        if (condition.Any is { } any)
            return CompileGroup(TriggerWhenMode.Any, any, triggerName, sources, problems);
        if (condition.All is { } all)
            return CompileGroup(TriggerWhenMode.All, all, triggerName, sources, problems);

        if (string.Equals(condition.Type, TriggerSourceTypes.Time, StringComparison.Ordinal))
        {
            TimeTriggerSchedule? schedule = TimeTriggerSchedule.TryCreate(condition, _clock.Now);
            if (schedule is null)
            {
                problems.Add(TriggerLoadProblem.Warning(
                    triggerName,
                    $"Trigger '{triggerName}' was skipped: its time source is invalid",
                    TriggerProblemCode.SkippedInvalidTimeSource));
                return null;
            }

            int timeIndex = sources.Count;
            sources.Add(new CompiledTriggerSource(condition.Type!, schedule, condition.RunMissed ?? false));
            return CompiledTriggerCondition.Source(timeIndex);
        }

        int sourceIndex = sources.Count;
        sources.Add(new CompiledTriggerSource(condition.Type!, null, false));
        return CompiledTriggerCondition.Source(sourceIndex);
    }

    private CompiledTriggerCondition? CompileGroup(
        TriggerWhenMode mode,
        IReadOnlyList<TriggerCondition> conditions,
        string triggerName,
        List<CompiledTriggerSource> sources,
        List<TriggerLoadProblem> problems)
    {
        List<CompiledTriggerCondition> children = [];
        foreach (TriggerCondition child in conditions)
        {
            if (child is null) continue;
            CompiledTriggerCondition? compiled = CompileCondition(child, triggerName, sources, problems);
            if (compiled is null) return null;
            children.Add(compiled);
        }

        return CompiledTriggerCondition.Group(mode, children);
    }
}
