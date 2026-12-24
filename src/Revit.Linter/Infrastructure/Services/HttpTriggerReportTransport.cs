using System.Net.Http;
using System.Net.Http.Headers;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;

namespace Revit.Linter.Infrastructure.Services;

/// <summary>Sends rendered trigger reports to HTTP endpoints with a POST request.</summary>
internal sealed class HttpTriggerReportTransport(HttpClient httpClient) : ITriggerReportTransport
{
    /// <inheritdoc />
    public async Task SendAsync(TriggerReportUpload upload, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, upload.Url);
        using ByteArrayContent content = new(upload.Content);
        content.Headers.ContentType = new MediaTypeHeaderValue(upload.ContentType) { CharSet = "utf-8" };
        request.Content = content;

        using HttpResponseMessage response = await httpClient
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Report endpoint returned HTTP {(int)response.StatusCode}.");
    }
}
