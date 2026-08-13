namespace Metawipe.Core.Ai;

/// <summary>
/// Configuration for optional local-AI metadata sensitivity detection.
/// </summary>
public sealed record LocalMetadataAiOptions(bool Enabled, Uri Endpoint, string Model)
{
    public static LocalMetadataAiOptions Disabled { get; } = new(
        Enabled: false,
        Endpoint: new Uri("http://localhost:11434/v1/", UriKind.Absolute),
        Model: "llama3.2:3b-instruct");

    public static LocalMetadataAiOptions FromEnvironment()
    {
        var defaults = Disabled;

        var enabled = ParseBoolean(Environment.GetEnvironmentVariable("METAWIPE_LOCAL_AI_ENABLED"));

        var endpoint = defaults.Endpoint;
        var endpointRaw = Environment.GetEnvironmentVariable("METAWIPE_LOCAL_AI_ENDPOINT");
        if (!string.IsNullOrWhiteSpace(endpointRaw) &&
            Uri.TryCreate(endpointRaw.Trim(), UriKind.Absolute, out var parsedEndpoint))
        {
            endpoint = parsedEndpoint;
        }

        var model = Environment.GetEnvironmentVariable("METAWIPE_LOCAL_AI_MODEL");
        if (string.IsNullOrWhiteSpace(model))
        {
            model = defaults.Model;
        }

        return new LocalMetadataAiOptions(enabled, endpoint, model.Trim());
    }

    public bool UsesLocalhostEndpoint =>
        Endpoint.IsLoopback ||
        string.Equals(Endpoint.Host, "localhost", StringComparison.OrdinalIgnoreCase);

    private static bool ParseBoolean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return value.Trim().ToLowerInvariant() is "1" or "true" or "yes" or "on";
    }
}
