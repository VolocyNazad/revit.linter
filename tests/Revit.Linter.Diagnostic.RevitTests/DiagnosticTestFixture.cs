using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Diagnostic.DI;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Services;
using Revit.Linter.ElementIgnoring.Abstractions.Services;
using Revit.Linter.Testing;
using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.Diagnostic.RevitTests;

/// <summary>
/// Shared fixture for the diagnostic module tests: service providers with the diagnostic module,
/// builders for registrations and the test doubles they are made of. It owns no document, so a test
/// class that never touches Revit document state pays for no document creation.
/// </summary>
public abstract class DiagnosticTestFixture : RevitApiTest
{
    private protected static ElementDiagnosticId CreateElementId(
        string code, string message = "Message", bool runsOnDemand = false) =>
        new(code, "Description", message, DiagnosticSeverity.Warning, true, false, "", runsOnDemand: runsOnDemand);

    private protected static DocumentDiagnosticId CreateDocumentId(
        string code, string message = "Message", bool isObsolete = false, string obsoleteDescription = "",
        bool runsOnDemand = false) =>
        new(code, "Description", message, DiagnosticSeverity.Warning, true, isObsolete, obsoleteDescription,
            runsOnDemand: runsOnDemand);

    /// <summary>
    /// Creates an element registration whose components all carry <paramref name="id"/>. Without an explicit
    /// diagnostic the registration reports every element as valid.
    /// </summary>
    private protected static ElementDiagnosticRegistration CreateElementRegistration(
        ElementDiagnosticId id,
        IElementDiagnostic? diagnostic = null,
        bool isActive = true,
        DiagnosticState? state = null,
        IReadOnlyList<IElementFix>? fixes = null) =>
        new(
            id,
            diagnostic ?? new ElementDiagnostic(id, DiagnosticFeedback.Valid),
            new ElementFilter(id, true),
            new ElementDocumentFilter(id, true),
            state ?? new DiagnosticState(isActive, DiagnosticSeverity.Warning, isHidden: false),
            fixes ?? [],
            []);

    /// <summary>
    /// Creates a document registration whose components all carry <paramref name="id"/>. Without an explicit
    /// diagnostic the registration reports the document as valid.
    /// </summary>
    private protected static DocumentDiagnosticRegistration CreateDocumentRegistration(
        DocumentDiagnosticId id,
        IDocumentDiagnostic? diagnostic = null,
        bool isActive = true,
        DiagnosticSeverity severity = DiagnosticSeverity.Warning,
        bool isHidden = false,
        IReadOnlyList<IDocumentFix>? fixes = null) =>
        new(
            id,
            diagnostic ?? new DocumentDiagnostic(id, DiagnosticFeedback.Valid),
            new DocumentFilter(id, true),
            new DiagnosticState(isActive, severity, isHidden),
            fixes ?? []);

    private protected static object GetArgument(DiagnosticReport report, string name) =>
        report.Message.Args.Single(argument => argument.Item1 == name).Item2;

    private protected static Exception? CaptureException(Action action)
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

    /// <summary>
    /// Builds a provider with the diagnostic module. The registrations, when given, are exposed through one
    /// registration provider; <paramref name="configure"/> can add further services before the module.
    /// </summary>
    private protected static ServiceProvider CreateServices(
        ReportSender? sender = null,
        Action<IServiceCollection>? configure = null,
        IReadOnlyList<ElementDiagnosticRegistration>? elementDiagnostics = null,
        IReadOnlyList<DocumentDiagnosticRegistration>? documentDiagnostics = null)
    {
        sender ??= new ReportSender();
        ServiceCollection services = new();
        services.AddSingleton<IDiagnosticReportSender>(sender);
        services.AddSingleton<IIgnoreElementDetector>(new IgnoreElementDetector(false));
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton(TestDocumentQueries.Create());
        services.AddSingleton<IDiagnosticConfigurationErrorState>(new TestConfigurationErrorState());
        services.AddSingleton<IBuiltInDiagnosticStateProvider>(new TestBuiltInStateProvider());
        if (elementDiagnostics is not null || documentDiagnostics is not null)
            services.AddSingleton<IDiagnosticRegistrationProvider>(
                new TestRegistrationProvider(elementDiagnostics, documentDiagnostics));
        configure?.Invoke(services);
        services.AddDiagnosticModule();
        return services.BuildServiceProvider();
    }

    private protected sealed class TestConfigurationErrorState : IDiagnosticConfigurationErrorState
    {
        public string? CurrentError { get; private set; }
        public int RuleErrorCount { get; private set; }
        public event EventHandler? Changed;
        public void BeginRefresh()
        {
            CurrentError = null;
            RuleErrorCount = 0;
        }

        public void SetFileErrors(IReadOnlyList<string> messages, Exception? parseError)
            => CurrentError = messages.Count == 0 ? null : string.Join(Environment.NewLine, messages);
        public void AddRuleErrors(IEnumerable<string> messages)
        {
            string[] ruleMessages = messages.Where(message => !string.IsNullOrWhiteSpace(message)).ToArray();
            RuleErrorCount += ruleMessages.Length;
            CurrentError = string.Join(Environment.NewLine, ruleMessages);
        }

        public void CompleteRefresh() => Changed?.Invoke(this, EventArgs.Empty);
    }

    private protected sealed class TestBuiltInStateProvider : IBuiltInDiagnosticStateProvider
    {
        public string ConfigurationPath => string.Empty;
        public IReadOnlyList<string> OverriddenCodes => [];
        public DiagnosticState GetState(string code, DiagnosticSeverity defaultSeverity, bool defaultIsActive)
            => new(defaultIsActive, defaultSeverity, isHidden: false);
    }

    private protected sealed class ReportSender : IDiagnosticReportSender
    {
        public List<DiagnosticReport> Reports { get; } = [];
        public void Send(DiagnosticReport report) => Reports.Add(report);
        public void SendMany(IReadOnlyList<DiagnosticReport> reports) => Reports.AddRange(reports);
    }

    private protected sealed class DocumentDiagnostic(
        DocumentDiagnosticId identity, params DiagnosticFeedback[] feedbacks)
        : IDocumentDiagnostic
    {
        public DocumentDiagnosticId Identity { get; } = identity;
        public int ExecutionCount { get; private set; }
        public IEnumerable<DiagnosticFeedback> Execute(Document targetDocument)
        {
            ExecutionCount++;
            return feedbacks;
        }
    }

    private protected sealed class DocumentFilter(DocumentDiagnosticId identity, bool result)
        : IDocumentDiagnosticFilter
    {
        public DocumentDiagnosticId Identity { get; } = identity;
        public bool IsRelevantFor(Document document) => result;
    }

    private protected sealed class ElementDiagnostic(ElementDiagnosticId identity, DiagnosticFeedback feedback)
        : IElementDiagnostic
    {
        public ElementDiagnosticId Identity { get; } = identity;
        public int ExecutionCount { get; private set; }
        public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
        {
            ExecutionCount++;
            return DiagnosticFeedbacks.Of(feedback);
        }
    }

    private protected sealed class ElementFilter(ElementDiagnosticId identity, bool result)
        : IElementDiagnosticFilter
    {
        public ElementDiagnosticId Identity { get; } = identity;
        public bool IsRelevantFor(Document document, Element element) => result;
    }

    private protected sealed class ElementDocumentFilter(ElementDiagnosticId identity, bool result)
        : IElementDiagnosticDocumentFilter
    {
        public ElementDiagnosticId Identity { get; } = identity;
        public bool IsRelevantFor(Document document) => result;
    }

    private protected sealed class ElementFix(ElementDiagnosticId identity) : IElementFix, IDisposable
    {
        public ElementDiagnosticId Identity { get; } = identity;
        public string Value => "Fix element";
        public bool IsDisposed { get; private set; }
        public bool Execute(Element targetElement) => true;
        public void Dispose() => IsDisposed = true;
    }

    private protected sealed class DocumentFix(DocumentDiagnosticId identity) : IDocumentFix
    {
        public DocumentDiagnosticId Identity { get; } = identity;
        public string Value => "Fix document";
        public bool Execute(Document targetDocument) => true;
    }

    private protected sealed class IgnoreElementDetector : IIgnoreElementDetector, IIgnoredElements
    {
        private readonly bool _elementIgnored;
        private readonly bool _documentIgnored;

        public IgnoreElementDetector(bool result) : this(result, result)
        {
        }

        public IgnoreElementDetector(bool elementIgnored, bool documentIgnored)
        {
            _elementIgnored = elementIgnored;
            _documentIgnored = documentIgnored;
        }

        public bool IsElementIgnored(string code, Element element) => _elementIgnored;
        public bool IsDocumentIgnored(string code, Document document) => _documentIgnored;
        public IIgnoredElements GetIgnoredElements(Document document) => this;
        public bool IsIgnored(string code, Element element) => _elementIgnored || _documentIgnored;
        public bool IsDocumentIgnored(string code) => _documentIgnored;
        public bool HasIgnoredElements(string code) => _elementIgnored;
    }

    private protected sealed class TestRegistrationProvider(
        IReadOnlyList<ElementDiagnosticRegistration>? elementDiagnostics = null,
        IReadOnlyList<DocumentDiagnosticRegistration>? documentDiagnostics = null)
        : IDiagnosticRegistrationProvider
    {
        public IEnumerable<ElementDiagnosticRegistration> GetElementDiagnostics() => elementDiagnostics ?? [];
        public IEnumerable<DocumentDiagnosticRegistration> GetDocumentDiagnostics() => documentDiagnostics ?? [];
    }

    private protected sealed class ValueStoreStub<T>(T value) : IValueStore<T> where T : class
    {
        public T CurrentValue { get; } = value;
        public IDisposable OnChange(Action<T> listener) => new EmptyDisposable();
        public void Update(Action<T> change) => change(CurrentValue);

        private sealed class EmptyDisposable : IDisposable
        {
            public void Dispose() { }
        }
    }
}
