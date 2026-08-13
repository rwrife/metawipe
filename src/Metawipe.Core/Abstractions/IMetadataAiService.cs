using Metawipe.Core.Models;

namespace Metawipe.Core.Abstractions;

/// <summary>
/// Optional local-only AI service for classifying free-text metadata values.
/// </summary>
public interface IMetadataAiService
{
    /// <summary>
    /// Returns <see langword="true"/> when the configured local endpoint is reachable.
    /// </summary>
    Task<bool> IsReachableAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Classifies one metadata field for likely sensitive content.
    /// </summary>
    Task<MetadataAiClassification> ClassifyAsync(MetadataField field, CancellationToken cancellationToken = default);
}
