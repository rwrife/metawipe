namespace Metawipe.Core.Models;

/// <summary>
/// Local-AI classification result for one metadata field.
/// </summary>
public sealed record MetadataAiClassification(bool IsSensitive, string? Rationale = null);
