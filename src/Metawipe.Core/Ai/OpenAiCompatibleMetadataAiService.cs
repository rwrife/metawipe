using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Metawipe.Core.Abstractions;
using Metawipe.Core.Models;

namespace Metawipe.Core.Ai;

/// <summary>
/// Local-only metadata classifier that uses an OpenAI-compatible chat endpoint
/// (for example Ollama or llama.cpp server running on localhost).
/// </summary>
public sealed class OpenAiCompatibleMetadataAiService : IMetadataAiService
{
    private const string SystemPrompt =
        "You classify metadata field text for likely sensitive personal data (PII). " +
        "Respond only with compact JSON: {\"isSensitive\":true|false,\"rationale\":\"...\"}.";

    private readonly HttpClient _httpClient;
    private readonly LocalMetadataAiOptions _options;

    public OpenAiCompatibleMetadataAiService(HttpClient httpClient, LocalMetadataAiOptions options)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options ?? throw new ArgumentNullException(nameof(options));

        if (!_options.UsesLocalhostEndpoint)
        {
            throw new InvalidOperationException(
                $"Local-AI endpoint must be localhost/loopback. Refusing endpoint '{_options.Endpoint}'.");
        }
    }

    /// <inheritdoc />
    public async Task<bool> IsReachableAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(_options.Endpoint, "models"));
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<MetadataAiClassification> ClassifyAsync(MetadataField field, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(field);

        var payload = new ChatCompletionsRequest(
            _options.Model,
            [
                new ChatMessage("system", SystemPrompt),
                new ChatMessage("user", BuildUserPrompt(field)),
            ],
            Temperature: 0);

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_options.Endpoint, "chat/completions"))
        {
            Content = JsonContent.Create(payload),
        };

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return new MetadataAiClassification(false, $"AI endpoint HTTP {(int)response.StatusCode}");
        }

        var rawJson = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParseResponse(rawJson);
    }

    private static string BuildUserPrompt(MetadataField field)
    {
        // Intentionally includes only extracted metadata text (group/name/value),
        // never raw file content.
        return $"Group: {field.Group}\nName: {field.Name}\nValue: {field.Value}";
    }

    private static MetadataAiClassification ParseResponse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var content = root
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(content))
            {
                return new MetadataAiClassification(false, "Empty AI response.");
            }

            if (TryParseStructuredResult(content, out var parsed))
            {
                return parsed;
            }

            var normalized = content.Trim().ToLowerInvariant();
            var sensitive = normalized.Contains("true") ||
                            normalized.Contains("sensitive") ||
                            normalized.Contains("pii");
            return new MetadataAiClassification(sensitive, content.Trim());
        }
        catch (Exception ex)
        {
            return new MetadataAiClassification(false, $"AI parse error: {ex.Message}");
        }
    }

    private static bool TryParseStructuredResult(string content, out MetadataAiClassification classification)
    {
        classification = new MetadataAiClassification(false, null);

        try
        {
            var candidate = JsonSerializer.Deserialize<ClassificationPayload>(content);
            if (candidate is null)
            {
                return false;
            }

            var isSensitive = candidate.IsSensitive ?? false;
            classification = new MetadataAiClassification(isSensitive, candidate.Rationale);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private sealed record ChatCompletionsRequest(string Model, IReadOnlyList<ChatMessage> Messages, double Temperature);

    private sealed record ChatMessage(string Role, string Content);

    private sealed record ClassificationPayload(
        [property: JsonPropertyName("isSensitive")] bool? IsSensitive,
        [property: JsonPropertyName("rationale")] string? Rationale);
}
