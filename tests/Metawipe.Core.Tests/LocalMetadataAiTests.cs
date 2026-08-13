using System.Net;
using System.Text;
using Metawipe.Core.Abstractions;
using Metawipe.Core.Ai;
using Metawipe.Core.Models;

namespace Metawipe.Core.Tests;

public sealed class LocalMetadataAiTests
{
    [Fact]
    public async Task AugmentAsync_WhenEndpointUnreachable_FallsBackWithoutChanges()
    {
        var document = new MetadataDocument("/tmp/sample.docx",
        [
            new MetadataField("OOXML-Core", "title", "Quarterly report by Jane Example", false, true),
        ]);

        var aiService = new StubMetadataAiService(isReachable: false, shouldClassifySensitive: true);
        var augmenter = new MetadataAiSensitivityAugmenter(aiService);

        var result = await augmenter.AugmentAsync(document);

        Assert.Same(document, result);
        Assert.Equal(0, aiService.ClassifyCalls);
        Assert.DoesNotContain(result.Fields, field => (field.SensitivitySource & SensitivityDetectionSource.Ai) != 0);
    }

    [Fact]
    public async Task AugmentAsync_WhenAiFlagsField_MarksSensitivityAsAiSourced()
    {
        var document = new MetadataDocument("/tmp/sample.docx",
        [
            new MetadataField("OOXML-Core", "title", "Contact John Smith at john@example.com", false, true),
            new MetadataField("OOXML-App", "Pages", "12", false, true),
        ]);

        var aiService = new StubMetadataAiService(isReachable: true, shouldClassifySensitive: true);
        var augmenter = new MetadataAiSensitivityAugmenter(aiService);

        var result = await augmenter.AugmentAsync(document);

        Assert.NotSame(document, result);
        var title = Assert.Single(result.Fields.Where(field => field.Name == "title"));
        Assert.True(title.IsSensitive);
        Assert.True((title.SensitivitySource & SensitivityDetectionSource.Ai) != 0);
    }

    [Fact]
    public async Task OpenAiService_ClassifyAsync_SendsOnlyMetadataText()
    {
        var handler = new RecordingHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    "{\"choices\":[{\"message\":{\"content\":\"{\\\"isSensitive\\\":true,\\\"rationale\\\":\\\"Contains email\\\"}\"}}]}",
                    Encoding.UTF8,
                    "application/json"),
            });

        using var httpClient = new HttpClient(handler);
        var options = new LocalMetadataAiOptions(true, new Uri("http://localhost:11434/v1/"), "llama3.2:3b-instruct");
        var service = new OpenAiCompatibleMetadataAiService(httpClient, options);

        var field = new MetadataField("OOXML-Core", "title", "Email john@example.com", false, true);
        var result = await service.ClassifyAsync(field);

        Assert.True(result.IsSensitive);
        Assert.Contains("Group: OOXML-Core", handler.LastRequestBody);
        Assert.Contains("Name: title", handler.LastRequestBody);
        Assert.Contains("Value: Email john@example.com", handler.LastRequestBody);
        Assert.DoesNotContain("/tmp/", handler.LastRequestBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OpenAiService_RejectsNonLocalhostEndpoint()
    {
        using var httpClient = new HttpClient(new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var options = new LocalMetadataAiOptions(true, new Uri("https://api.openai.com/v1/"), "gpt-4o-mini");

        var ex = Assert.Throws<InvalidOperationException>(() => new OpenAiCompatibleMetadataAiService(httpClient, options));
        Assert.Contains("localhost", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class StubMetadataAiService : IMetadataAiService
    {
        private readonly bool _isReachable;
        private readonly bool _shouldClassifySensitive;

        public StubMetadataAiService(bool isReachable, bool shouldClassifySensitive)
        {
            _isReachable = isReachable;
            _shouldClassifySensitive = shouldClassifySensitive;
        }

        public int ClassifyCalls { get; private set; }

        public Task<bool> IsReachableAsync(CancellationToken cancellationToken = default) => Task.FromResult(_isReachable);

        public Task<MetadataAiClassification> ClassifyAsync(MetadataField field, CancellationToken cancellationToken = default)
        {
            ClassifyCalls++;
            return Task.FromResult(new MetadataAiClassification(_shouldClassifySensitive, "stub"));
        }
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        public string LastRequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestBody = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);

            return _responder(request);
        }
    }
}
