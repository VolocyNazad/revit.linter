using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Diagnostic.DI;
using Revit.Linter.ElementAccentor.DI;
using Revit.Linter.ElementDiagnostics.DI;
using Revit.Linter.Testing;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class DiagnosticCatalogTests : DiagnosticTestFixture
{
    [Test]
    public async Task Catalog_aggregates_registrations_and_fixes_from_providers()
    {
        ElementDiagnosticId elementId = CreateElementId("ELM-CATALOG");
        DocumentDiagnosticId documentId = CreateDocumentId("DOC-CATALOG");
        ElementFix elementFix = new(elementId);
        DocumentFix documentFix = new(documentId);
        ElementDiagnosticRegistration elementRegistration = CreateElementRegistration(
            elementId, fixes: [elementFix]);
        DocumentDiagnosticRegistration documentRegistration = CreateDocumentRegistration(
            documentId, fixes: [documentFix]);

        using ServiceProvider services = CreateServices(configure: collection =>
        {
            collection.AddSingleton<IDiagnosticRegistrationProvider>(
                new TestRegistrationProvider(elementDiagnostics: [elementRegistration]));
            collection.AddSingleton<IDiagnosticRegistrationProvider>(
                new TestRegistrationProvider(documentDiagnostics: [documentRegistration]));
        });

        IDiagnosticCatalog catalog = services.GetRequiredService<IDiagnosticCatalog>();
        using IDiagnosticCatalogSnapshotLease lease = catalog.AcquireSnapshot();
        using IDiagnosticCatalogSnapshotLease secondLease = catalog.AcquireSnapshot();
        DiagnosticCatalogSnapshot snapshot = lease.Snapshot;

        await Assert.That(ReferenceEquals(snapshot, secondLease.Snapshot)).IsTrue();
        await Assert.That(snapshot.ElementDiagnostics is ElementDiagnosticRegistration[]).IsFalse();
        await Assert.That(snapshot.DocumentDiagnostics is DocumentDiagnosticRegistration[]).IsFalse();
        await Assert.That(CaptureException(() =>
            ((IList<ElementDiagnosticRegistration>)snapshot.ElementDiagnostics).Add(elementRegistration)))
            .IsTypeOf<NotSupportedException>();
        await Assert.That(snapshot.ElementDiagnostics).Count().IsEqualTo(1);
        await Assert.That(snapshot.DocumentDiagnostics).Count().IsEqualTo(1);
        await Assert.That(ReferenceEquals(snapshot.ElementDiagnostics[0].Fixes.Single(), elementFix)).IsTrue();
        await Assert.That(ReferenceEquals(snapshot.DocumentDiagnostics[0].Fixes.Single(), documentFix)).IsTrue();
    }

    [Test]
    public async Task Catalog_snapshot_preserves_the_tour_system_tag()
    {
        ElementDiagnosticId tourId = new(
            "TOUR-CATALOG", "Description", "Message", DiagnosticSeverity.Warning, true, false, "",
            systemTags: [DiagnosticTags.Tour]);
        ElementDiagnosticId regularId = CreateElementId("ELM-CATALOG");
        using ServiceProvider services = CreateServices(configure: collection =>
        {
            collection.AddSingleton<IDiagnosticRegistrationProvider>(
                new TestRegistrationProvider(elementDiagnostics:
                [
                    CreateElementRegistration(tourId),
                    CreateElementRegistration(regularId),
                ]));
        });

        IDiagnosticCatalog catalog = services.GetRequiredService<IDiagnosticCatalog>();
        services.GetRequiredService<IDiagnosticCatalogScope>().BeginSession();
        using IDiagnosticCatalogSnapshotLease lease = catalog.AcquireSnapshot();

        ElementDiagnosticRegistration tourRegistration = lease.Snapshot.ElementDiagnostics
            .Single(registration => registration.Identity.Code == "TOUR-CATALOG");
        ElementDiagnosticRegistration regularRegistration = lease.Snapshot.ElementDiagnostics
            .Single(registration => registration.Identity.Code == "ELM-CATALOG");

        await Assert.That(tourRegistration.Identity.SystemTags).Contains(DiagnosticTags.Tour);
        await Assert.That(tourRegistration.Identity.SystemTags).DoesNotContain(DiagnosticTags.Example);
        await Assert.That(regularRegistration.Identity.SystemTags).DoesNotContain(DiagnosticTags.Tour);
    }

    [Test]
    public async Task Session_scope_hides_tour_checks_while_no_session_is_active()
    {
        ElementDiagnosticId tourId = new(
            "TOUR-SCOPE", "Description", "Message", DiagnosticSeverity.Warning, true, false, "",
            systemTags: [DiagnosticTags.Tour]);
        ElementDiagnosticId regularId = CreateElementId("ELM-SCOPE");
        using ServiceProvider services = CreateServices(elementDiagnostics:
            [CreateElementRegistration(tourId), CreateElementRegistration(regularId)]);
        IDiagnosticCatalog catalog = services.GetRequiredService<IDiagnosticCatalog>();
        IDiagnosticCatalogScope scope = services.GetRequiredService<IDiagnosticCatalogScope>();

        using (IDiagnosticCatalogSnapshotLease idle = catalog.AcquireSnapshot())
        {
            await Assert.That(idle.Snapshot.ElementDiagnostics).Count().IsEqualTo(1);
            await Assert.That(idle.Snapshot.ElementDiagnostics[0].Identity.Code).IsEqualTo("ELM-SCOPE");
        }

        scope.BeginSession();

        using (IDiagnosticCatalogSnapshotLease active = catalog.AcquireSnapshot())
            await Assert.That(active.Snapshot.ElementDiagnostics).Count().IsEqualTo(2);

        scope.EndSession();

        using IDiagnosticCatalogSnapshotLease ended = catalog.AcquireSnapshot();
        await Assert.That(ended.Snapshot.ElementDiagnostics).Count().IsEqualTo(1);
        await Assert.That(ended.Snapshot.ElementDiagnostics[0].Identity.Code).IsEqualTo("ELM-SCOPE");
    }

    [Test]
    public async Task Scope_narrows_the_catalog_to_the_focused_check_and_restores_it()
    {
        ElementDiagnosticId tourId = new(
            "TOUR-SCOPE", "Description", "Message", DiagnosticSeverity.Warning, true, false, "",
            systemTags: [DiagnosticTags.Tour]);
        ElementDiagnosticId regularId = CreateElementId("ELM-SCOPE");
        using ServiceProvider services = CreateServices(elementDiagnostics:
            [CreateElementRegistration(tourId), CreateElementRegistration(regularId)]);
        IDiagnosticCatalog catalog = services.GetRequiredService<IDiagnosticCatalog>();
        IDiagnosticCatalogScope scope = services.GetRequiredService<IDiagnosticCatalogScope>();
        DiagnosticCatalogChangeOrigin? changeOrigin = null;
        catalog.Changed += (_, args) => changeOrigin = args.Origin;

        scope.Focus("TOUR-SCOPE");

        using (IDiagnosticCatalogSnapshotLease narrowed = catalog.AcquireSnapshot())
        {
            await Assert.That(narrowed.Snapshot.ElementDiagnostics).Count().IsEqualTo(1);
            await Assert.That(narrowed.Snapshot.ElementDiagnostics[0].Identity.Code).IsEqualTo("TOUR-SCOPE");
        }

        await Assert.That(changeOrigin).IsEqualTo(DiagnosticCatalogChangeOrigin.Scope);

        scope.Clear();

        using IDiagnosticCatalogSnapshotLease restored = catalog.AcquireSnapshot();
        await Assert.That(restored.Snapshot.ElementDiagnostics).Count().IsEqualTo(2);
    }

    [Test]
    public async Task Disposing_catalog_disposes_owned_components()
    {
        ElementDiagnosticId id = CreateElementId("ELM-DISPOSE");
        ElementFix fix = new(id);
        ServiceProvider services = CreateServices(elementDiagnostics:
            [CreateElementRegistration(id, fixes: [fix])]);
        _ = services.GetRequiredService<IDiagnosticCatalog>();

        await services.DisposeAsync();

        await Assert.That(fix.IsDisposed).IsTrue();
    }

    [Test]
    public async Task Active_lease_defers_snapshot_disposal()
    {
        ElementDiagnosticId id = CreateElementId("ELM-LEASE");
        ElementFix fix = new(id);
        ServiceProvider services = CreateServices(elementDiagnostics:
            [CreateElementRegistration(id, fixes: [fix])]);
        IDiagnosticCatalogSnapshotLease lease = services
            .GetRequiredService<IDiagnosticCatalog>()
            .AcquireSnapshot();

        await services.DisposeAsync();

        await Assert.That(fix.IsDisposed).IsFalse();

        lease.Dispose();

        await Assert.That(fix.IsDisposed).IsTrue();
    }

    [Test]
    public async Task Refresh_publishes_new_version_and_retires_previous_snapshot()
    {
        RefreshingRegistrationProvider provider = new();
        using ServiceProvider services = CreateServices(configure: collection =>
            collection.AddSingleton<IDiagnosticRegistrationProvider>(provider));
        IDiagnosticCatalog catalog = services.GetRequiredService<IDiagnosticCatalog>();
        using IDiagnosticCatalogSnapshotLease oldLease = catalog.AcquireSnapshot();
        long? changedVersion = null;
        DiagnosticCatalogChangeOrigin? changeOrigin = null;
        catalog.Changed += (_, args) =>
        {
            changedVersion = args.Version;
            changeOrigin = args.Origin;
        };

        catalog.Refresh();
        using IDiagnosticCatalogSnapshotLease newLease = catalog.AcquireSnapshot();

        await Assert.That(oldLease.Version).IsEqualTo(1);
        await Assert.That(newLease.Version).IsEqualTo(2);
        await Assert.That(changedVersion).IsEqualTo(2);
        await Assert.That(changeOrigin).IsEqualTo(DiagnosticCatalogChangeOrigin.Manual);
        await Assert.That(ReferenceEquals(oldLease.Snapshot, newLease.Snapshot)).IsFalse();
        await Assert.That(provider.Fixes[0].IsDisposed).IsFalse();

        oldLease.Dispose();

        await Assert.That(provider.Fixes[0].IsDisposed).IsTrue();
        await Assert.That(provider.Fixes[1].IsDisposed).IsFalse();
    }

    [Test]
    public async Task Failed_refresh_keeps_current_snapshot_and_does_not_raise_changed()
    {
        RefreshingRegistrationProvider provider = new();
        using ServiceProvider services = CreateServices(configure: collection =>
            collection.AddSingleton<IDiagnosticRegistrationProvider>(provider));
        IDiagnosticCatalog catalog = services.GetRequiredService<IDiagnosticCatalog>();
        using IDiagnosticCatalogSnapshotLease before = catalog.AcquireSnapshot();
        bool changed = false;
        catalog.Changed += (_, _) => changed = true;
        provider.ThrowOnCreate = true;

        Exception? exception = CaptureException(catalog.Refresh);
        using IDiagnosticCatalogSnapshotLease after = catalog.AcquireSnapshot();

        await Assert.That(exception).IsTypeOf<InvalidOperationException>();
        await Assert.That(changed).IsFalse();
        await Assert.That(after.Version).IsEqualTo(before.Version);
        await Assert.That(ReferenceEquals(after.Snapshot, before.Snapshot)).IsTrue();
    }

    [Test]
    public async Task Change_notifications_are_debounced_into_one_refresh()
    {
        RefreshingRegistrationProvider provider = new();
        TestCatalogChangeSource changeSource = new();
        using ServiceProvider services = CreateServices(configure: collection =>
        {
            collection.AddSingleton<IDiagnosticRegistrationProvider>(provider);
            collection.AddSingleton<IDiagnosticCatalogChangeSource>(changeSource);
        });
        IDiagnosticCatalog catalog = services.GetRequiredService<IDiagnosticCatalog>();
        using IDiagnosticCatalogSnapshotLease initial = catalog.AcquireSnapshot();
        DiagnosticCatalogChangeOrigin? changeOrigin = null;
        TaskCompletionSource<bool> changed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        catalog.Changed += (_, args) =>
        {
            changeOrigin = args.Origin;
            changed.TrySetResult(true);
        };

        changeSource.Notify();
        changeSource.Notify();
        changeSource.Notify();
        await WaitForAsync(changed.Task, "catalog changed event");
        using IDiagnosticCatalogSnapshotLease refreshed = catalog.AcquireSnapshot();

        await Assert.That(initial.Version).IsEqualTo(1);
        await Assert.That(refreshed.Version).IsEqualTo(2);
        await Assert.That(changeOrigin).IsEqualTo(DiagnosticCatalogChangeOrigin.ExternalFile);
    }

    [Test]
    public async Task Automatic_refresh_keeps_snapshot_on_failure_and_recovers_on_next_change()
    {
        RefreshingRegistrationProvider provider = new();
        TestCatalogChangeSource changeSource = new();
        using ServiceProvider services = CreateServices(configure: collection =>
        {
            collection.AddSingleton<IDiagnosticRegistrationProvider>(provider);
            collection.AddSingleton<IDiagnosticCatalogChangeSource>(changeSource);
        });
        IDiagnosticCatalog catalog = services.GetRequiredService<IDiagnosticCatalog>();
        using IDiagnosticCatalogSnapshotLease initial = catalog.AcquireSnapshot();
        Exception? refreshError = null;
        int refreshFailureCount = 0;
        TaskCompletionSource<bool> failed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        catalog.RefreshFailed += (_, args) =>
        {
            refreshError = args.Exception;
            refreshFailureCount++;
            failed.TrySetResult(true);
        };
        provider.ThrowOnCreate = true;

        changeSource.Notify();
        await WaitForAsync(failed.Task, "catalog refresh failure");
        using IDiagnosticCatalogSnapshotLease afterFailure = catalog.AcquireSnapshot();

        TaskCompletionSource<bool> recoveredChange = new(TaskCreationOptions.RunContinuationsAsynchronously);
        catalog.Changed += (_, _) => recoveredChange.TrySetResult(true);
        provider.ThrowOnCreate = false;
        changeSource.Notify();
        await WaitForAsync(recoveredChange.Task, "catalog recovery refresh");
        using IDiagnosticCatalogSnapshotLease recovered = catalog.AcquireSnapshot();

        await Assert.That(afterFailure.Version).IsEqualTo(initial.Version);
        await Assert.That(ReferenceEquals(afterFailure.Snapshot, initial.Snapshot)).IsTrue();
        await Assert.That(refreshFailureCount).IsEqualTo(1);
        await Assert.That(refreshError).IsTypeOf<InvalidOperationException>();
        await Assert.That(recovered.Version).IsEqualTo(2);
        await Assert.That(ReferenceEquals(recovered.Snapshot, initial.Snapshot)).IsFalse();
    }

    [Test]
    public async Task Disposed_catalog_rejects_new_operations_but_active_lease_remains_valid()
    {
        ServiceProvider services = CreateServices();
        IDiagnosticCatalog catalog = services.GetRequiredService<IDiagnosticCatalog>();
        IDiagnosticCatalogSnapshotLease lease = catalog.AcquireSnapshot();

        await services.DisposeAsync();

        await Assert.That(CaptureException(() => catalog.AcquireSnapshot()))
            .IsTypeOf<ObjectDisposedException>();
        await Assert.That(CaptureException(catalog.Refresh))
            .IsTypeOf<ObjectDisposedException>();
        await Assert.That(lease.Snapshot).IsNotNull();

        lease.Dispose();
        lease.Dispose();
    }

    [Test]
    public async Task Disposing_catalog_unsubscribes_from_change_sources()
    {
        TestCatalogChangeSource changeSource = new();
        ServiceProvider services = CreateServices(configure: collection =>
            collection.AddSingleton<IDiagnosticCatalogChangeSource>(changeSource));
        _ = services.GetRequiredService<IDiagnosticCatalog>();
        await Assert.That(changeSource.ListenerCount).IsEqualTo(1);

        await services.DisposeAsync();

        await Assert.That(changeSource.ListenerCount).IsEqualTo(0);
    }

    [Test]
    public async Task Failing_changed_handler_does_not_block_other_handlers()
    {
        RefreshingRegistrationProvider provider = new();
        using ServiceProvider services = CreateServices(configure: collection =>
            collection.AddSingleton<IDiagnosticRegistrationProvider>(provider));
        IDiagnosticCatalog catalog = services.GetRequiredService<IDiagnosticCatalog>();
        int successfulHandlerCalls = 0;
        catalog.Changed += (_, _) => throw new InvalidOperationException("Handler failed.");
        catalog.Changed += (_, _) => successfulHandlerCalls++;

        Exception? exception = CaptureException(catalog.Refresh);
        using IDiagnosticCatalogSnapshotLease lease = catalog.AcquireSnapshot();

        await Assert.That(exception).IsNull();
        await Assert.That(successfulHandlerCalls).IsEqualTo(1);
        await Assert.That(lease.Version).IsEqualTo(2);
    }

    [Test]
    public async Task Snapshot_factory_disposes_partial_result_when_provider_throws()
    {
        ThrowingRegistrationProvider provider = new();
        using ServiceProvider services = CreateServices(configure: collection =>
            collection.AddSingleton<IDiagnosticRegistrationProvider>(provider));
        Exception? exception = CaptureException(
            () => services.GetRequiredService<IDiagnosticCatalog>());

        await Assert.That(exception).IsTypeOf<InvalidOperationException>();
        await Assert.That(provider.Fix.IsDisposed).IsTrue();
    }

    [Test]
    public async Task Catalog_rejects_registration_with_mismatched_component_code()
    {
        ElementDiagnosticId registrationId = CreateElementId("ELM-REGISTRATION");
        ElementDiagnosticId diagnosticId = CreateElementId("ELM-DIAGNOSTIC");
        using ServiceProvider services = CreateServices(elementDiagnostics:
        [
            CreateElementRegistration(
                registrationId, new ElementDiagnostic(diagnosticId, DiagnosticFeedback.Valid))
        ]);

        Exception? exception = CaptureException(
            () => services.GetRequiredService<IDiagnosticCatalog>());

        await Assert.That(exception).IsTypeOf<InvalidOperationException>();
        await Assert.That(exception!.Message).Contains("ELM-REGISTRATION");
        await Assert.That(exception.Message).Contains("ELM-DIAGNOSTIC");
    }

    [Test]
    public async Task Snapshot_factory_disposes_components_when_validation_fails()
    {
        ElementDiagnosticId registrationId = CreateElementId("ELM-INVALID");
        ElementDiagnosticId diagnosticId = CreateElementId("ELM-OTHER");
        ElementFix fix = new(registrationId);
        using ServiceProvider services = CreateServices(elementDiagnostics:
        [
            CreateElementRegistration(
                registrationId,
                new ElementDiagnostic(diagnosticId, DiagnosticFeedback.Valid),
                fixes: [fix])
        ]);

        _ = CaptureException(() => services.GetRequiredService<IDiagnosticCatalog>());

        await Assert.That(fix.IsDisposed).IsTrue();
    }

    [Test]
    public async Task Built_in_provider_creates_complete_registrations()
    {
        ServiceCollection collection = new();
        collection.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        collection.AddSingleton(TestDocumentQueries.Create());
        collection.AddSingleton<IDiagnosticConfigurationErrorState>(new TestConfigurationErrorState());
        collection.AddSingleton<IBuiltInDiagnosticStateProvider>(new TestBuiltInStateProvider());
        collection.AddSingleton<IElementVisualizationPipelineFactory, TestElementVisualizationPipelineFactory>();
        collection.AddElementAccentor();
        collection.AddElementDiagnostics();
        collection.AddDiagnosticModule();
        await using ServiceProvider services = collection.BuildServiceProvider();

        IDiagnosticCatalog catalog = services.GetRequiredService<IDiagnosticCatalog>();
        using IDiagnosticCatalogSnapshotLease lease = catalog.AcquireSnapshot();
        DiagnosticCatalogSnapshot snapshot = lease.Snapshot;

        await Assert.That(snapshot.ElementDiagnostics.Count).IsGreaterThan(0);
        await Assert.That(snapshot.ElementDiagnostics.All(registration =>
            registration.Identity.Code == registration.Diagnostic.Identity.Code &&
            registration.Identity.Code == registration.Filter.Identity.Code &&
            registration.Identity.Code == registration.DocumentFilter.Identity.Code)).IsTrue();
        await Assert.That(snapshot.ElementDiagnostics.SelectMany(registration => registration.Fixes).Any()).IsTrue();
        await Assert.That(snapshot.ElementDiagnostics.All(registration =>
            registration.VisualizationPipelines.Count > 0)).IsTrue();

        foreach (ElementDiagnosticId identity in snapshot.ElementDiagnostics.Select(registration => registration.Identity))
        {
            IReadOnlyList<string> systemTags = identity.SystemTags;
            string? discipline = DiagnosticTags.DisciplineForCode(identity.Code);

            await Assert.That(systemTags[0]).IsEqualTo(DiagnosticTags.BuiltIn);
            int documentKindStart;
            if (discipline is null)
            {
                documentKindStart = 1;
                await Assert.That(systemTags).DoesNotContain(DiagnosticTags.Shared);
                await Assert.That(systemTags).DoesNotContain(DiagnosticTags.Systems);
                await Assert.That(systemTags).DoesNotContain(DiagnosticTags.Architecture);
            }
            else
            {
                documentKindStart = 2;
                await Assert.That(systemTags[1]).IsEqualTo(discipline);
                await Assert.That(systemTags.Count(tag => string.Equals(tag, discipline, StringComparison.Ordinal)))
                    .IsEqualTo(1);
            }

            await Assert.That(systemTags.Skip(documentKindStart)
                .Where(tag => tag != DiagnosticTags.Preview)
                .All(tag => tag == DiagnosticTags.Project || tag == DiagnosticTags.Family)).IsTrue();
            await Assert.That(systemTags.Contains(DiagnosticTags.Preview)).IsEqualTo(identity.IsPreview);
        }
    }

    /// <summary>
    /// Waits until the background catalog work signals <paramref name="signal"/>, failing the test
    /// when it does not happen within the timeout.
    /// </summary>
    /// <remarks>
    /// The catalog debounces file notifications, so the refresh is not observable immediately. A
    /// fixed delay would make every passing run pay the whole debounce interval and would fail as
    /// soon as a slower machine needs more margin.
    /// </remarks>
    private static async Task WaitForAsync(Task signal, string description)
    {
        Task completed = await Task.WhenAny(signal, Task.Delay(TimeSpan.FromSeconds(5)));
        if (!ReferenceEquals(completed, signal))
            throw new TimeoutException($"The {description} was not signalled within the timeout.");
        await signal;
    }

    private sealed class TestElementVisualizationPipelineFactory : IElementVisualizationPipelineFactory
    {
        public IElementVisualizationPipeline Create(
            ElementDiagnosticId identity,
            string name,
            IReadOnlyList<ElementVisualizationStepDefinition> steps) => new TestElementVisualizationPipeline(identity, name);
    }

    private sealed class TestElementVisualizationPipeline(ElementDiagnosticId identity, string value)
        : IElementVisualizationPipeline
    {
        public ElementDiagnosticId Identity { get; } = identity;
        public string Value { get; } = value;
        public bool IsRestored { get; private set; }
        public bool Apply(ElementVisualizationContext context) => true;
        public void Restore() => IsRestored = true;
        public void Dispose() => Restore();
    }

    private sealed class RefreshingRegistrationProvider : IDiagnosticRegistrationProvider
    {
        private int _generation;

        public bool ThrowOnCreate { get; set; }
        public List<ElementFix> Fixes { get; } = [];

        public IEnumerable<DocumentDiagnosticRegistration> GetDocumentDiagnostics() => [];

        public IEnumerable<ElementDiagnosticRegistration> GetElementDiagnostics()
        {
            if (ThrowOnCreate) throw new InvalidOperationException("Snapshot creation failed.");

            int generation = ++_generation;
            ElementDiagnosticId id = CreateElementId($"ELM-REFRESH-{generation}");
            ElementFix fix = new(id);
            Fixes.Add(fix);
            return [CreateElementRegistration(id, fixes: [fix])];
        }
    }

    private sealed class ThrowingRegistrationProvider : IDiagnosticRegistrationProvider
    {
        private readonly ElementDiagnosticId _id = CreateElementId("ELM-PARTIAL");

        public ElementFix Fix { get; }

        public ThrowingRegistrationProvider()
        {
            Fix = new ElementFix(_id);
        }

        public IEnumerable<ElementDiagnosticRegistration> GetElementDiagnostics()
        {
            yield return CreateElementRegistration(_id, fixes: [Fix]);
            throw new InvalidOperationException("Provider failed.");
        }

        public IEnumerable<DocumentDiagnosticRegistration> GetDocumentDiagnostics() => [];
    }

    private sealed class TestCatalogChangeSource : IDiagnosticCatalogChangeSource
    {
        private Action? _listener;
        public int ListenerCount => _listener?.GetInvocationList().Length ?? 0;
        public IDisposable OnChange(Action listener)
        {
            _listener += listener;
            return new DisposableCallback(() => _listener -= listener);
        }

        public void Notify() => _listener?.Invoke();

        private sealed class DisposableCallback(Action dispose) : IDisposable
        {
            public void Dispose() => dispose();
        }
    }
}
