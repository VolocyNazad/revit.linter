using Microsoft.Extensions.Logging;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Writes one prepared report request to the configured destinations of a trigger.</summary>
internal sealed class TriggerReportDestinationWriter : IDisposable
{
    private readonly IDiagnosticReportExportWriter _writer;
    private readonly IDiagnosticReportContentRenderer _renderer;
    private readonly ITriggerReportTransport _transport;
    private readonly ILogger<TriggerReportDestinationWriter> _logger;
    private readonly Lock _sync = new();
    private readonly Lock _renderSync = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly HashSet<Task> _pendingSends = [];
    private bool _disposed;

    public TriggerReportDestinationWriter(
        IDiagnosticReportExportWriter writer,
        IDiagnosticReportContentRenderer renderer,
        ITriggerReportTransport transport,
        ILogger<TriggerReportDestinationWriter> logger)
    {
        _writer = writer;
        _renderer = renderer;
        _transport = transport;
        _logger = logger;
    }

    /// <summary>Writes the report to every configured destination.</summary>
    /// <param name="triggerName">The trigger name used in log messages.</param>
    /// <param name="destinations">The configured destinations.</param>
    /// <param name="request">The report request to write.</param>
    /// <param name="documentTitle">The checked document title used in the path template.</param>
    /// <param name="now">The local moment of the run.</param>
    public void Write(
        string triggerName,
        IReadOnlyList<CompiledTriggerReportDestination> destinations,
        DiagnosticReportExportRequest request,
        string documentTitle,
        DateTimeOffset now)
    {
        string documentsDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        foreach (CompiledTriggerReportDestination destination in destinations)
        {
            if (string.Equals(destination.Type, "http", StringComparison.OrdinalIgnoreCase))
            {
                SendHttp(triggerName, destination, request, documentTitle);
                continue;
            }

            if (!string.Equals(destination.Type, "local", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning(
                    "Trigger '{TriggerName}' has an unsupported report destination type '{DestinationType}'",
                    triggerName,
                    destination.Type);
                continue;
            }

            if (destination.PathTemplate is not { } template || string.IsNullOrWhiteSpace(template))
            {
                _logger.LogWarning(
                    "Trigger '{TriggerName}' has a local report destination without a path",
                    triggerName);
                continue;
            }

            try
            {
                string path = TriggerReportPath.Expand(
                    template,
                    documentsDirectory,
                    documentTitle,
                    now,
                    destination.Format);
                path = TriggerReportPath.MakeUnique(path, File.Exists);
                string? directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);

                DiagnosticReportExportResult result = _writer.Write(request, path);
                if (!result.Completed)
                {
                    _logger.LogWarning(
                        "The report of trigger '{TriggerName}' could not be written to {Path}: no exporter matches the path",
                        triggerName,
                        path);
                    continue;
                }

                _logger.LogInformation(
                    "Trigger '{TriggerName}' wrote its report to {Path}",
                    triggerName,
                    result.FilePath);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "The report of trigger '{TriggerName}' could not be written to {Template}",
                    triggerName,
                    destination.PathTemplate);
            }
        }
    }

    /// <summary>Cancels pending remote report sends when the add-in shuts down.</summary>
    public void Dispose()
    {
        Task[] pending;
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            pending = [.. _pendingSends];
            _pendingSends.Clear();
        }

        _lifetime.Cancel();
        if (pending.Length > 0)
        {
            try
            {
                Task.WhenAll(pending).Wait(1000, CancellationToken.None);
            }
            catch (AggregateException)
            {
                // Pending sends are abandoned on shutdown; their own handlers log failures.
            }
        }

        _lifetime.Dispose();
    }

    private void SendHttp(
        string triggerName,
        CompiledTriggerReportDestination destination,
        DiagnosticReportExportRequest request,
        string documentTitle)
    {
        if (!Uri.TryCreate(destination.Url, UriKind.Absolute, out Uri? url)
            || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
        {
            _logger.LogWarning(
                "Trigger '{TriggerName}' has an invalid HTTP report destination url '{Url}'",
                triggerName,
                destination.Url);
            return;
        }

        string format = DiagnosticReportFormat.Normalize(destination.Format);
        if (format.Length == 0) format = "html";
        string safeUrl = GetSafeUrl(url);

        CancellationToken cancellationToken;
        lock (_sync)
        {
            if (_disposed) return;
            cancellationToken = _lifetime.Token;
        }

        Task sendTask = Task.Run(
            () => SendHttpAsync(triggerName, url, format, request, documentTitle, safeUrl, cancellationToken),
            cancellationToken);
        lock (_sync)
        {
            if (_disposed) return;
            _pendingSends.Add(sendTask);
        }

        _ = sendTask.ContinueWith(
            completed =>
            {
                lock (_sync) _pendingSends.Remove(completed);
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private async Task SendHttpAsync(
        string triggerName,
        Uri url,
        string format,
        DiagnosticReportExportRequest request,
        string documentTitle,
        string safeUrl,
        CancellationToken cancellationToken)
    {
        try
        {
            DiagnosticReportRenderedContent? content;
            lock (_renderSync) content = _renderer.Render(request, format);
            if (content is null)
            {
                _logger.LogWarning(
                    "The report of trigger '{TriggerName}' could not be rendered in format '{Format}'",
                    triggerName,
                    format);
                return;
            }

            TriggerReportUpload upload = new(
                url,
                triggerName,
                documentTitle,
                content.Format,
                content.ContentType,
                content.Content);
            await _transport.SendAsync(upload, cancellationToken).ConfigureAwait(false);
            _logger.LogInformation(
                "Trigger '{TriggerName}' sent its report to {Url}",
                triggerName,
                safeUrl);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The add-in is shutting down; the pending send is intentionally abandoned.
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "The report of trigger '{TriggerName}' could not be sent to {Url}",
                triggerName,
                safeUrl);
        }
    }

    private static string GetSafeUrl(Uri url)
    {
        if (string.IsNullOrEmpty(url.UserInfo)) return url.GetLeftPart(UriPartial.Path);

        UriBuilder sanitized = new(url)
        {
            UserName = string.Empty,
            Password = string.Empty,
        };
        return sanitized.Uri.GetLeftPart(UriPartial.Path);
    }
}
