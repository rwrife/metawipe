using Metawipe.Core.Abstractions;
using Metawipe.Core.Models;

namespace Metawipe.Core.Ai;

/// <summary>
/// Applies optional local-AI sensitivity detection over free-text metadata fields.
/// </summary>
public sealed class MetadataAiSensitivityAugmenter
{
    private readonly IMetadataAiService _aiService;

    public MetadataAiSensitivityAugmenter(IMetadataAiService aiService)
    {
        _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
    }

    public async Task<MetadataDocument> AugmentAsync(
        MetadataDocument document,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (!await _aiService.IsReachableAsync(cancellationToken))
        {
            return document;
        }

        var updatedFields = new List<MetadataField>(document.Fields.Count);
        var changed = false;

        foreach (var field in document.Fields)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!IsFreeTextCandidate(field))
            {
                updatedFields.Add(field);
                continue;
            }

            MetadataAiClassification aiResult;
            try
            {
                aiResult = await _aiService.ClassifyAsync(field, cancellationToken);
            }
            catch
            {
                updatedFields.Add(field);
                continue;
            }

            if (!aiResult.IsSensitive)
            {
                updatedFields.Add(field);
                continue;
            }

            var updated = field with
            {
                IsSensitive = true,
                SensitivitySource = field.SensitivitySource | SensitivityDetectionSource.Ai,
            };

            changed = changed ||
                      field.IsSensitive != updated.IsSensitive ||
                      field.SensitivitySource != updated.SensitivitySource;

            updatedFields.Add(updated);
        }

        return changed
            ? new MetadataDocument(document.SourcePath, updatedFields)
            : document;
    }

    private static bool IsFreeTextCandidate(MetadataField field)
    {
        if (string.IsNullOrWhiteSpace(field.Value))
        {
            return false;
        }

        if (field.Value.Length > 2_000)
        {
            return false;
        }

        var hasLetters = field.Value.Any(char.IsLetter);
        if (!hasLetters)
        {
            return false;
        }

        // Focus AI calls on likely free-text fields to minimize unnecessary traffic.
        var normalizedName = field.Name.Trim().ToLowerInvariant();
        return normalizedName.Contains("title") ||
               normalizedName.Contains("subject") ||
               normalizedName.Contains("description") ||
               normalizedName.Contains("comment") ||
               normalizedName.Contains("keyword") ||
               normalizedName.Contains("author") ||
               normalizedName.Contains("creator") ||
               normalizedName.Contains("client") ||
               normalizedName.Contains("note");
    }
}
