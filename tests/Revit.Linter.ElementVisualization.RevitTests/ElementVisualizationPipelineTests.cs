using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.ElementAccentor.Abstractions.Models;
using Revit.Linter.ElementAccentor.Abstractions.Services;
using Revit.Linter.ElementAccentor.DI;
using Revit.Linter.ElementVisualization.Abstractions.Models;
using Revit.Linter.ElementVisualization.Abstractions.Services;

namespace Revit.Linter.ElementVisualization.RevitTests;

public sealed class ElementVisualizationPipelineTests : ProjectDocumentTestBase
{
    [Test]
    public async Task Restore_runs_completed_steps_in_reverse_order_once()
    {
        RecordingGraphicsService graphicsService = new();
        using TestPipeline pipeline = CreatePipeline(graphicsService);

        bool result = pipeline.Apply(CreateContext());
        pipeline.Restore();
        pipeline.Restore();

        await Assert.That(result).IsTrue();
        await Assert.That(graphicsService.Events.SequenceEqual(
            ["apply:First", "apply:Second", "restore:Second", "restore:First"])).IsTrue();
    }

    [Test]
    public async Task Apply_failure_restores_already_completed_steps()
    {
        RecordingGraphicsService graphicsService = new(throwOnApply: 2);
        using TestPipeline pipeline = CreatePipeline(graphicsService);

        Exception? exception = CaptureException(() => pipeline.Apply(CreateContext()));
        pipeline.Restore();

        await Assert.That(exception).IsTypeOf<InvalidOperationException>();
        await Assert.That(graphicsService.Events.SequenceEqual(
            ["apply:First", "apply:Second", "restore:First"])).IsTrue();
    }

    [Test]
    public async Task Accent_step_uses_registered_service_and_restores_it()
    {
        RecordingAccentService accentService = new();
        using TestPipeline pipeline = new(
            CreateIdentity(),
            new RecordingGraphicsService(),
            [new AccentElementsStep(AccentElementsType.IsolateElementsOnView, ["First"])],
            [accentService]);

        bool result = pipeline.Apply(CreateContext());
        pipeline.Restore();

        await Assert.That(result).IsTrue();
        await Assert.That(accentService.Events.SequenceEqual(["apply:First", "restore:First"])).IsTrue();
    }

    [Test]
    public async Task Apply_activates_the_view_once_after_the_steps_when_no_step_needs_it()
    {
        List<string> events = [];
        bool documentWasModifiable = true;
        using TestPipeline pipeline = CreatePipeline(new RecordingGraphicsService(events));

        bool result = pipeline.Apply(CreateContext(_ =>
        {
            documentWasModifiable = _document!.IsModifiable;
            events.Add("activate");
        }));

        await Assert.That(result).IsTrue();
        await Assert.That(events.SequenceEqual(
            ["apply:First", "apply:Second", "activate"])).IsTrue();
        await Assert.That(documentWasModifiable).IsFalse();
    }

    [Test]
    public async Task Apply_activates_the_view_before_a_show_step_and_keeps_the_declared_order()
    {
        // A step that needs the view on screen splits the pipeline: the preceding steps are committed
        // and the view is activated in that committed state, then the remaining steps run. The declared
        // order of the steps never changes.
        List<string> events = [];
        List<bool> isolateModifiable = [];
        List<bool> showModifiable = [];
        List<bool> activationModifiable = [];

        RecordingAccentService isolateService = new(
            AccentElementsType.IsolateElementsOnView, events, "isolate", isolateModifiable);
        RecordingAccentService showService = new(
            AccentElementsType.ShowElements, events, "show", showModifiable);

        using TestPipeline pipeline = new(
            CreateIdentity(),
            new RecordingGraphicsService(),
            [
                new AccentElementsStep(AccentElementsType.IsolateElementsOnView, ["First"]),
                new AccentElementsStep(AccentElementsType.ShowElements, ["First"]),
                new AccentElementsStep(AccentElementsType.IsolateElementsOnView, ["Second"])
            ],
            [isolateService, showService]);

        bool result = pipeline.Apply(CreateContext(_ =>
        {
            activationModifiable.Add(_document!.IsModifiable);
            events.Add("activate");
        }));

        await Assert.That(result).IsTrue();
        await Assert.That(events.SequenceEqual(
            ["apply:isolate:First", "activate", "apply:show:First", "apply:isolate:Second"])).IsTrue();
        await Assert.That(isolateModifiable.SequenceEqual([true, true])).IsTrue();
        await Assert.That(showModifiable.SequenceEqual([false])).IsTrue();
        await Assert.That(activationModifiable.SequenceEqual([false])).IsTrue();
    }

    [Test]
    public async Task Apply_activates_the_view_before_the_first_step_when_the_pipeline_starts_with_show()
    {
        List<string> events = [];
        List<bool> showModifiable = [];
        RecordingAccentService showService = new(
            AccentElementsType.ShowElements, events, "show", showModifiable);
        RecordingGraphicsService graphicsService = new();

        using TestPipeline pipeline = new(
            CreateIdentity(),
            graphicsService,
            [
                new AccentElementsStep(AccentElementsType.ShowElements, ["First"]),
                new OverrideElementsStep(["Second"], new ViewGraphicsStyle())
            ],
            [showService]);

        bool result = pipeline.Apply(CreateContext(_ => events.Add("activate")));

        await Assert.That(result).IsTrue();
        await Assert.That(events.SequenceEqual(
            ["activate", "apply:show:First"])).IsTrue();
        await Assert.That(graphicsService.Events.SequenceEqual(["apply:Second"])).IsTrue();
        await Assert.That(showModifiable.SequenceEqual([false])).IsTrue();
    }

    [Test]
    public async Task Set_category_visibility_step_runs_through_the_category_service()
    {
        RecordingCategoriesService categoriesService = new();
        using TestPipeline pipeline = new(
            CreateIdentity(),
            new RecordingGraphicsService(),
            [
                new SetCategoryVisibilityStep(
                    [BuiltInCategory.OST_VolumeOfInterest], CategoryVisibilityMode.Hide, [])
            ],
            categoriesService: categoriesService);

        bool result = pipeline.Apply(CreateContext());

        await Assert.That(result).IsTrue();
        await Assert.That(categoriesService.Categories.SequenceEqual(
            [BuiltInCategory.OST_VolumeOfInterest])).IsTrue();
        await Assert.That(categoriesService.Mode is CategoryVisibilityMode.Hide).IsTrue();
    }

    [Test]
    public async Task Restore_failure_throws_and_retains_sessions_for_retry()
    {
        // Locks the failure-containment contract the report presenter relies on when a restore
        // runs outside a valid API context: the failure is reported to the caller, the sessions
        // are retained for the next retry, and the streak is logged once as an error and then
        // as warnings rather than spamming the log on every trigger.
        CapturingLogger logger = new();
        using TestPipeline pipeline = new(
            CreateIdentity(),
            new RecordingGraphicsService(),
            [new AccentElementsStep(AccentElementsType.IsolateElementsOnView, ["First"])],
            [new RecordingAccentService(restoreThrows: true)],
            logger);

        bool applied = pipeline.Apply(CreateContext());
        Exception? firstRestore = CaptureException(pipeline.Restore);
        Exception? secondRestore = CaptureException(pipeline.Restore);

        await Assert.That(applied).IsTrue();
        await Assert.That(firstRestore).IsTypeOf<InvalidOperationException>();
        await Assert.That(secondRestore).IsTypeOf<InvalidOperationException>();
        await Assert.That(logger.Levels.Count(level => level == LogLevel.Error)).IsEqualTo(1);
        await Assert.That(logger.Levels.Count(level => level == LogLevel.Warning)).IsEqualTo(1);
        await Assert.That(logger.Levels
            .Where(level => level is LogLevel.Error or LogLevel.Warning)
            .SequenceEqual([LogLevel.Error, LogLevel.Warning])).IsTrue();
    }

    [Test]
    public async Task Restore_treats_sessions_whose_objects_were_deleted_as_restored()
    {
        // Reproduces the reported failure: a visualization is applied, then the objects it
        // compensates are deleted (in the report the user undid the visualization view creation).
        // The session stayed in the pipeline and failed on every trigger, and Apply could not run
        // because it restores the previous state first.
        Document document = _document!;
        Wall wall = CreateWall(document);
        CapturingLogger logger = new();
        using TestPipeline pipeline = new(
            CreateIdentity(),
            new RecordingGraphicsService(),
            [new AccentElementsStep(AccentElementsType.IsolateElementsOnView, ["First"])],
            [new DeletedElementAccentService(wall)],
            logger);

        bool applied = pipeline.Apply(CreateContext());
        DeleteElement(document, wall);

        Exception? restore = CaptureException(pipeline.Restore);
        bool reapplied = pipeline.Apply(CreateContext());

        await Assert.That(applied).IsTrue();
        await Assert.That(restore).IsNull();
        await Assert.That(reapplied).IsTrue();
        await Assert.That(logger.Levels.Count(level => level == LogLevel.Warning)).IsEqualTo(1);
        await Assert.That(logger.Levels.Contains(LogLevel.Error)).IsFalse();
    }

    [Test]
    public async Task Restore_treats_a_view_revit_cannot_modify_as_restored()
    {
        // A view template can start controlling the detail level while the visualization is shown,
        // and Revit then rejects the restore. The retained session used to block every later Apply;
        // the failed session now counts as restored with a warning.
        Document document = _document!;
        View3D view;
        using (Transaction transaction = new(document, "Create the detail level view"))
        {
            transaction.Start();
            ViewFamilyType viewFamilyType = new FilteredElementCollector(document)
                .OfClass(typeof(ViewFamilyType))
                .Cast<ViewFamilyType>()
                .First(type => type.ViewFamily == ViewFamily.ThreeDimensional);
            view = View3D.CreateIsometric(document, viewFamilyType.Id);
            view.DetailLevel = ViewDetailLevel.Coarse;
            transaction.Commit();
        }

        using ServiceProvider services = new ServiceCollection()
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .AddElementAccentor()
            .BuildServiceProvider();
        IViewSettingsService viewSettings = services.GetRequiredService<IViewSettingsService>();
        CapturingLogger logger = new();
        using TestPipeline pipeline = new(
            CreateIdentity(),
            new RecordingGraphicsService(),
            [new DetailLevelStep(ViewDetailLevel.Fine, [])],
            logger: logger,
            viewSettingsService: viewSettings);
        ElementVisualizationContext context = new(
            document, view, new Dictionary<string, IReadOnlyCollection<ElementId>>());

        bool applied = pipeline.Apply(context);

        using (Transaction transaction = new(document, "Lock the detail level with a template"))
        {
            transaction.Start();
            View template = view.CreateViewTemplate();
            template.DetailLevel = ViewDetailLevel.Fine;
            view.ViewTemplateId = template.Id;
            transaction.Commit();
        }

        await Assert.That(view.CanModifyDetailLevel()).IsFalse();
        Exception? restore = CaptureException(pipeline.Restore);
        bool reapplied = pipeline.Apply(context);

        await Assert.That(applied).IsTrue();
        await Assert.That(restore).IsNull();
        await Assert.That(reapplied).IsTrue();
        await Assert.That(logger.Levels.Count(level => level == LogLevel.Warning)).IsEqualTo(1);
        await Assert.That(logger.Levels.Contains(LogLevel.Error)).IsFalse();
    }

    private static Wall CreateWall(Document document)
    {
        using Transaction transaction = new(document, "Create an element for the restore test");
        transaction.Start();
        Level level = Level.Create(document, 0);
        Wall wall = Wall.Create(
            document,
            Line.CreateBound(XYZ.Zero, new XYZ(10, 0, 0)),
            level.Id,
            false);
        transaction.Commit();
        return wall;
    }

    private static void DeleteElement(Document document, Element element)
    {
        using Transaction transaction = new(document, "Delete the element the session compensates");
        transaction.Start();
        document.Delete(element.Id);
        transaction.Commit();
    }

    private static TestPipeline CreatePipeline(IOverrideElementGraphicsService graphicsService) => new(
        CreateIdentity(),
        graphicsService,
        [
            new OverrideElementsStep(["First"], new ViewGraphicsStyle()),
            new OverrideElementsStep(["Second"], new ViewGraphicsStyle())
        ]);

    private static ElementDiagnosticId CreateIdentity() => new(
        "TEST", "Test", "Test", DiagnosticSeverity.Message, true, false, string.Empty);

    private ElementVisualizationContext CreateContext(Action<View>? viewActivator = null) => new(
        _document!,
        GetView(_document!),
        new Dictionary<string, IReadOnlyCollection<ElementId>>
        {
            ["First"] = [CreateElementId(1)],
            ["Second"] = [CreateElementId(2)]
        },
        viewActivator);

    private static View GetView(Document document) => new FilteredElementCollector(document)
        .OfClass(typeof(View))
        .Cast<View>()
        .First(view => !view.IsTemplate);

    private static ElementId CreateElementId(int value)
#if !AFTER2024
        => new(value);
#else
        => new((long)value);
#endif

    private static Exception? CaptureException(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    private sealed class TestPipeline(
        ElementDiagnosticId identity,
        IOverrideElementGraphicsService graphicsService,
        IReadOnlyList<ElementVisualizationStep> steps,
        IEnumerable<IAccentElementsService>? accentServices = null,
        ILogger? logger = null,
        ISetCategoryVisibilityService? categoriesService = null,
        IViewSettingsService? viewSettingsService = null)
        : ElementVisualizationPipelineBase(
            identity, "Test", accentServices ?? [], graphicsService, new UnusedFilterService(),
            categoriesService ?? new UnusedCategoriesService(), viewSettingsService ?? new UnusedViewSettingsService(),
            logger ?? NullLogger<ElementVisualizationPipelineBase>.Instance)
    {
        protected override IReadOnlyList<ElementVisualizationStep> Steps { get; } = steps;
    }

    private sealed class RecordingAccentService(
        AccentElementsType type = AccentElementsType.IsolateElementsOnView,
        List<string>? events = null,
        string? label = null,
        List<bool>? modifiableStates = null,
        bool restoreThrows = false) : IAccentElementsService
    {
        public AccentElementsType Type => type;
        public List<string> Events { get; } = events ?? [];

        public bool RunOnce(Document document, params ElementId[] elementIds) =>
            throw new InvalidOperationException("RunOnce should not be used by the pipeline.");

        public IRestoreSession Apply(
            Document document,
            View view,
            IReadOnlyCollection<ElementId> elementIds)
        {
            string key = elementIds.Single() == CreateElementId(1) ? "First" : "Second";
            modifiableStates?.Add(document.IsModifiable);
            Events.Add(label is null ? $"apply:{key}" : $"apply:{label}:{key}");
            return restoreThrows
                ? new ThrowingSession()
                : new TestSession(() =>
                    Events.Add(label is null ? $"restore:{key}" : $"restore:{label}:{key}"));
        }
    }

    private sealed class DeletedElementAccentService(Element element) : IAccentElementsService
    {
        public AccentElementsType Type => AccentElementsType.IsolateElementsOnView;

        public bool RunOnce(Document document, params ElementId[] elementIds) =>
            throw new InvalidOperationException("RunOnce should not be used by the pipeline.");

        public IRestoreSession Apply(
            Document document,
            View view,
            IReadOnlyCollection<ElementId> elementIds) =>
            // Reading the id of a deleted element throws InvalidObjectException, the same failure
            // the ShowElements restore raised on the deleted visualization view.
            new TestSession(() => _ = element.Id);
    }

    private sealed class RecordingGraphicsService(
        List<string>? events = null,
        int throwOnApply = -1) : IOverrideElementGraphicsService
    {
        private int _applyCount;

        public List<string> Events { get; } = events ?? [];

        public IRestoreSession Apply(
            Document document,
            View view,
            IReadOnlyCollection<ElementId> elementIds,
            ViewGraphicsStyle style)
        {
            _applyCount++;
            string key = elementIds.Single() == CreateElementId(1) ? "First" : "Second";
            Events.Add($"apply:{key}");
            if (_applyCount == throwOnApply)
                throw new InvalidOperationException("Apply failed.");

            return new TestSession(() => Events.Add($"restore:{key}"));
        }
    }

    private sealed class UnusedFilterService : IOverrideFilterGraphicsService
    {
        public IRestoreSession Apply(
            Document document, View view, IReadOnlyCollection<ElementId> elementIds, ViewGraphicsStyle style) =>
            throw new InvalidOperationException("The filter service should not be used by this test.");
    }

    private sealed class UnusedCategoriesService : ISetCategoryVisibilityService
    {
        public IRestoreSession Apply(
            Document document,
            View view,
            IReadOnlyList<BuiltInCategory> categories,
            CategoryVisibilityMode mode) =>
            throw new InvalidOperationException("The categories service should not be used by this test.");
    }

    private sealed class RecordingCategoriesService : ISetCategoryVisibilityService
    {
        public List<BuiltInCategory> Categories { get; } = [];
        public CategoryVisibilityMode? Mode { get; private set; }

        public IRestoreSession Apply(
            Document document,
            View view,
            IReadOnlyList<BuiltInCategory> categories,
            CategoryVisibilityMode mode)
        {
            Categories.AddRange(categories);
            Mode = mode;
            return new TestSession(static () => { });
        }
    }

    private sealed class UnusedViewSettingsService : IViewSettingsService
    {
        public IRestoreSession ApplyDetailLevel(Document document, View view, ViewDetailLevel level) =>
            throw new InvalidOperationException("The view settings service should not be used by this test.");

        public IRestoreSession ApplyDisplayStyle(Document document, View view, DisplayStyle style) =>
            throw new InvalidOperationException("The view settings service should not be used by this test.");
    }

    private sealed class TestSession(Action restore) : IRestoreSession
    {
        private Action? _restore = restore;
        public void Restore() => Interlocked.Exchange(ref _restore, null)?.Invoke();
        public void Dispose() => Restore();
    }

    private sealed class ThrowingSession : IRestoreSession
    {
        public void Restore() => throw new InvalidOperationException("Restore failed.");
        public void Dispose() { }
    }

    private sealed class CapturingLogger : ILogger
    {
        public List<LogLevel> Levels { get; } = [];

        IDisposable ILogger.BeginScope<TState>(TState state) => new NullScope();

        bool ILogger.IsEnabled(LogLevel logLevel) => true;

        void ILogger.Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Levels.Add(logLevel);

        private sealed class NullScope : IDisposable
        {
            public void Dispose() { }
        }
    }
}
