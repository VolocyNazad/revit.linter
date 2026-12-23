using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.DiagnosticTriggers.Services;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerReportDestinationWriterTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), nameof(TriggerReportDestinationWriterTests), Guid.NewGuid().ToString("N"));

    public TriggerReportDestinationWriterTests() => Directory.CreateDirectory(_directory);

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
    public void Writes_to_every_local_destination_and_adds_a_suffix_on_collision()
    {
        string path = Path.Combine(_directory, "nested", "report.html");
        FakeWriter writer = new();
        TriggerReportDestinationWriter destinationWriter = CreateWriter(writer);
        CompiledTriggerReportDestination destination = new("local", null, path);

        destinationWriter.Write("trigger", [destination, destination], CreateRequest(), "Document", DateTimeOffset.Now);

        Assert.Equal(2, writer.Paths.Count);
        Assert.Equal(path, writer.Paths[0]);
        Assert.EndsWith("report-2.html", writer.Paths[1], StringComparison.Ordinal);
        Assert.True(File.Exists(writer.Paths[0]));
    }

    [Fact]
    public void Unsupported_destination_is_skipped_and_a_failing_destination_does_not_stop_the_next()
    {
        string failing = Path.Combine(_directory, "failing.html");
        string working = Path.Combine(_directory, "working.html");
        FakeWriter writer = new(path => path == failing ? throw new IOException("disk full") : null);
        TriggerReportDestinationWriter destinationWriter = CreateWriter(writer);

        destinationWriter.Write(
            "trigger",
            [
                new CompiledTriggerReportDestination("remote", null, Path.Combine(_directory, "remote.html")),
                new CompiledTriggerReportDestination("local", null, failing),
                new CompiledTriggerReportDestination("local", null, working),
            ],
            CreateRequest(),
            "Document",
            DateTimeOffset.Now);

        Assert.Equal([failing, working], writer.Paths);
    }

    [Fact]
    public void Incomplete_export_is_ignored_without_throwing()
    {
        FakeWriter writer = new() { Result = new DiagnosticReportExportResult(false, null, null) };
        TriggerReportDestinationWriter destinationWriter = CreateWriter(writer);

        destinationWriter.Write(
            "trigger",
            [new CompiledTriggerReportDestination("local", null, Path.Combine(_directory, "report.html"))],
            CreateRequest(),
            "Document",
            DateTimeOffset.Now);

        Assert.Single(writer.Paths);
    }

    [Fact]
    public async Task Sends_http_destination_with_rendered_content()
    {
        FakeWriter writer = new();
        DiagnosticReportRenderedContent content = new("json", "application/json", [1, 2, 3]);
        FakeContentRenderer renderer = new(content);
        FakeTransport transport = new();
        TriggerReportDestinationWriter destinationWriter = CreateWriter(writer, renderer, transport);

        destinationWriter.Write(
            "trigger",
            [new CompiledTriggerReportDestination("http", "json", null, "https://reports.example.test/revit?token=secret")],
            CreateRequest(),
            "Document",
            DateTimeOffset.Now);

        Task<TriggerReportUpload> uploadTask = transport.Upload.Task;
        Task completed = await Task.WhenAny(
            uploadTask,
            Task.Delay(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Same(uploadTask, completed);

        TriggerReportUpload upload = await uploadTask;
        Assert.Equal(new Uri("https://reports.example.test/revit?token=secret"), upload.Url);
        Assert.Equal("trigger", upload.TriggerName);
        Assert.Equal("Document", upload.DocumentTitle);
        Assert.Equal("json", upload.Format);
        Assert.Equal("application/json", upload.ContentType);
        Assert.Equal([1, 2, 3], upload.Content);
        Assert.Empty(writer.Paths);
        Assert.Equal(1, renderer.Calls);
    }

    [Fact]
    public async Task Disposing_cancels_a_pending_http_send()
    {
        FakeWriter writer = new();
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeTransport transport = new((_, cancellationToken) =>
        {
            started.TrySetResult(true);
            cancellationToken.Register(() => cancelled.TrySetResult(true));
            return Task.Delay(Timeout.Infinite, cancellationToken);
        });
        TriggerReportDestinationWriter destinationWriter = CreateWriter(writer, transport: transport);

        destinationWriter.Write(
            "trigger",
            [new CompiledTriggerReportDestination("http", "json", null, "https://reports.example.test/revit")],
            CreateRequest(),
            "Document",
            DateTimeOffset.Now);

        Task completed = await Task.WhenAny(
            started.Task,
            Task.Delay(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Same(started.Task, completed);

        destinationWriter.Dispose();

        Task cancelledTask = await Task.WhenAny(
            cancelled.Task,
            Task.Delay(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Same(cancelled.Task, cancelledTask);
        Assert.True(await cancelled.Task);
    }

    [Fact]
    public async Task Http_log_removes_user_info_from_the_reported_url()
    {
        FakeWriter writer = new();
        FakeTransport transport = new();
        RecordingLogger logger = new();
        using TriggerReportDestinationWriter destinationWriter = CreateWriter(writer, transport: transport, logger: logger);

        destinationWriter.Write(
            "trigger",
            [new CompiledTriggerReportDestination("http", "json", null, "https://user:secret@reports.example.test/revit?token=secret")],
            CreateRequest(),
            "Document",
            DateTimeOffset.Now);

        TriggerReportUpload upload = await WaitForUploadAsync(transport.Upload.Task);
        Assert.Equal(new Uri("https://user:secret@reports.example.test/revit?token=secret"), upload.Url);
        await WaitUntilAsync(() =>
            logger.Messages.Any(message => message.Contains("https://reports.example.test/revit", StringComparison.Ordinal)));
        string[] messages = logger.Messages;
        Assert.Contains(messages, message => message.Contains("https://reports.example.test/revit", StringComparison.Ordinal));
        Assert.DoesNotContain(messages, message => message.Contains("user:secret", StringComparison.Ordinal));
        Assert.DoesNotContain(messages, message => message.Contains("token=secret", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Concurrent_http_sends_serialize_report_rendering()
    {
        FakeWriter writer = new();
        BlockingContentRenderer renderer = new();
        FakeTransport transport = new();
        using TriggerReportDestinationWriter destinationWriter = CreateWriter(writer, renderer: renderer, transport: transport);
        try
        {
            destinationWriter.Write(
                "first",
                [new CompiledTriggerReportDestination("http", "json", null, "https://reports.example.test/first")],
                CreateRequest(),
                "Document",
                DateTimeOffset.Now);
            Assert.Same(
                renderer.FirstEntered,
                await Task.WhenAny(
                    renderer.FirstEntered,
                    Task.Delay(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)));

            destinationWriter.Write(
                "second",
                [new CompiledTriggerReportDestination("http", "json", null, "https://reports.example.test/second")],
                CreateRequest(),
                "Document",
                DateTimeOffset.Now);
            await Task.Delay(150, TestContext.Current.CancellationToken);

            Assert.Equal(1, renderer.CallCount);
            Assert.Equal(1, renderer.MaxConcurrent);

            renderer.Release();
            await WaitUntilAsync(() => renderer.CallCount == 2);
            Assert.Equal(1, renderer.MaxConcurrent);
        }
        finally
        {
            renderer.Release();
        }
    }

    private static async Task<TriggerReportUpload> WaitForUploadAsync(Task<TriggerReportUpload> uploadTask)
    {
        Task completed = await Task.WhenAny(
            uploadTask,
            Task.Delay(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Same(uploadTask, completed);
        return await uploadTask;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow >= deadline) Assert.Fail("The expected report state was not reached.");
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    private static TriggerReportDestinationWriter CreateWriter(
        FakeWriter writer,
        IDiagnosticReportContentRenderer? renderer = null,
        FakeTransport? transport = null,
        ILogger<TriggerReportDestinationWriter>? logger = null) =>
        new(
            writer,
            renderer ?? new FakeContentRenderer(),
            transport ?? new FakeTransport(),
            logger ?? NullLogger<TriggerReportDestinationWriter>.Instance);

    private static DiagnosticReportExportRequest CreateRequest() => new(
        [],
        0,
        "Document",
        null,
        [],
        [],
        new DiagnosticReportExportLabels
        {
            Culture = CultureInfo.InvariantCulture,
            UiCulture = CultureInfo.InvariantCulture,
            SeverityHeader = "Severity",
            CodeHeader = "Code",
            MessageHeader = "Message",
            DocumentHeader = "Document",
            CreatedHeader = "Created",
            TagsHeader = "Tags",
            ReportTitle = "Report",
            GeneratedLabel = "Generated",
            TotalLabel = "Total",
            SummaryByCodeTitle = "Summary",
            CountHeader = "Count",
            DetailsTitle = "Details",
            NoResultsText = "No results",
            ErrorText = "Error",
            WarningText = "Warning",
            MessageText = "Message",
            AllDocumentsText = "All documents",
            SearchLabel = "Search",
            SearchPlaceholder = "Search",
            SeverityFilterLabel = "Severity",
            CodeFilterLabel = "Code",
            DocumentFilterLabel = "Document",
            TagFilterLabel = "Tag",
            GroupByLabel = "Group by",
            GroupNoneText = "None",
            AllText = "All",
            ClearFiltersText = "Clear",
            ResetColumnWidthsText = "Reset",
            FilteredCountFormat = "{0} of {1}",
        },
        "2025",
        "build",
        "1.0",
        DateTimeOffset.Now);

    private sealed class FakeContentRenderer(DiagnosticReportRenderedContent? content = null) : IDiagnosticReportContentRenderer
    {
        public int Calls { get; private set; }

        public DiagnosticReportRenderedContent? Render(DiagnosticReportExportRequest request, string format)
        {
            Calls++;
            return content ?? new DiagnosticReportRenderedContent(format, "text/plain", []);
        }
    }

    private sealed class BlockingContentRenderer : IDiagnosticReportContentRenderer
    {
        private readonly TaskCompletionSource<bool> _firstEntered =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _release =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _active;
        private int _calls;
        private int _maxConcurrent;

        public Task FirstEntered => _firstEntered.Task;
        public int CallCount => Volatile.Read(ref _calls);
        public int MaxConcurrent => Volatile.Read(ref _maxConcurrent);

        public void Release() => _release.TrySetResult(true);

        public DiagnosticReportRenderedContent? Render(DiagnosticReportExportRequest request, string format)
        {
            int active = Interlocked.Increment(ref _active);
            UpdateMaxConcurrent(active);
            if (Interlocked.Increment(ref _calls) == 1) _firstEntered.TrySetResult(true);
            _release.Task.GetAwaiter().GetResult();
            Interlocked.Decrement(ref _active);
            return new DiagnosticReportRenderedContent(format, "text/plain", []);
        }

        private void UpdateMaxConcurrent(int active)
        {
            int current;
            do
            {
                current = Volatile.Read(ref _maxConcurrent);
                if (active <= current) return;
            }
            while (Interlocked.CompareExchange(ref _maxConcurrent, active, current) != current);
        }
    }

    private sealed class RecordingLogger : ILogger<TriggerReportDestinationWriter>
    {
        private readonly List<string> _messages = [];

        public string[] Messages
        {
            get
            {
                lock (_messages) return [.. _messages];
            }
        }

        IDisposable ILogger.BeginScope<TState>(TState state) => new NullScope();

        bool ILogger.IsEnabled(LogLevel logLevel) => true;

        void ILogger.Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            lock (_messages) _messages.Add(formatter(state, exception));
        }

        private sealed class NullScope : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }

    private sealed class FakeTransport(
        Func<TriggerReportUpload, CancellationToken, Task>? handler = null) : ITriggerReportTransport
    {
        public TaskCompletionSource<TriggerReportUpload> Upload { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task SendAsync(TriggerReportUpload upload, CancellationToken cancellationToken = default)
        {
            Upload.TrySetResult(upload);
            return handler is null ? Task.CompletedTask : handler(upload, cancellationToken);
        }
    }

    private sealed class FakeWriter(Func<string, Exception?>? failure = null) : IDiagnosticReportExportWriter
    {
        public List<string> Paths { get; } = [];
        public DiagnosticReportExportResult Result { get; init; } = new(true, null, ".html");
        public IReadOnlyList<IDiagnosticReportExporter> Exporters => [];

        public string SuggestFileName(DiagnosticReportExportRequest request) => "report";

        public DiagnosticReportExportResult Write(
            DiagnosticReportExportRequest request, string fileName, IDiagnosticReportExporter? exporter = null)
        {
            Paths.Add(fileName);
            Exception? exception = failure?.Invoke(fileName);
            if (exception is not null) throw exception;
            if (Result.Completed) File.WriteAllText(fileName, "report");
            return Result with { FilePath = Result.Completed ? fileName : null };
        }
    }
}
