using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.Infrastructure.Services;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class HttpTriggerReportTransportTests
{
    [Fact]
    public async Task Sends_a_post_with_the_rendered_bytes_and_content_type()
    {
        RecordingHandler handler = new(HttpStatusCode.OK);
        using HttpClient client = new(handler);
        HttpTriggerReportTransport transport = new(client);
        TriggerReportUpload upload = new(
            new Uri("https://reports.example.test/revit-linter"),
            "trigger",
            "Project.rvt",
            "json",
            "application/json",
            [1, 2, 3]);

        await transport.SendAsync(upload, TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal(upload.Url, handler.RequestUri);
        Assert.Equal("application/json", handler.ContentType?.MediaType);
        Assert.Equal("utf-8", handler.ContentType?.CharSet);
        Assert.Equal([1, 2, 3], handler.Body);
    }

    [Fact]
    public async Task Non_success_status_throws()
    {
        RecordingHandler handler = new(HttpStatusCode.InternalServerError);
        using HttpClient client = new(handler);
        HttpTriggerReportTransport transport = new(client);
        TriggerReportUpload upload = new(
            new Uri("https://reports.example.test/revit-linter"),
            "trigger",
            "Project.rvt",
            "json",
            "application/json",
            [1, 2, 3]);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            transport.SendAsync(upload, TestContext.Current.CancellationToken));
    }

    private sealed class RecordingHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public Uri? RequestUri { get; private set; }
        public MediaTypeHeaderValue? ContentType { get; private set; }
        public byte[] Body { get; private set; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Method = request.Method;
            RequestUri = request.RequestUri;
            ContentType = request.Content?.Headers.ContentType;
#if NET8_0_OR_GREATER
            Body = request.Content is null
                ? []
                : await request.Content.ReadAsByteArrayAsync(cancellationToken);
#else
            Body = request.Content is null
                ? []
                : await request.Content.ReadAsByteArrayAsync();
#endif
            return new HttpResponseMessage(statusCode);
        }
    }
}
