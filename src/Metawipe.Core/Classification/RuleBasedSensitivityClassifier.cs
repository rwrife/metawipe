using Metawipe.Core.Abstractions;
using Metawipe.Core.Models;

namespace Metawipe.Core.Classification;

/// <summary>
/// Default rule-based classifier for metadata sensitivity.
/// </summary>
public sealed class RuleBasedSensitivityClassifier : ISensitivityClassifier
{
    private static readonly string[] SensitiveTerms =
    [
        "gps", "latitude", "longitude", "author", "creator", "owner", "artist",
        "email", "phone", "serial", "device", "address", "person", "name", "software",
    ];

    /// <inheritdoc />
    public bool IsSensitive(MetadataField field) => Assess(field).IsSensitive;

    /// <inheritdoc />
    public SensitivityAssessment Assess(MetadataField field)
    {
        ArgumentNullException.ThrowIfNull(field);

        if (field.IsSensitive)
        {
            var source = field.SensitivitySource == SensitivityDetectionSource.None
                ? SensitivityDetectionSource.RuleBased
                : field.SensitivitySource | SensitivityDetectionSource.RuleBased;
            return new SensitivityAssessment(true, source);
        }

        var candidate = $"{field.Group}:{field.Name}:{field.Value}".ToLowerInvariant();
        var isSensitive = SensitiveTerms.Any(candidate.Contains);
        return isSensitive
            ? new SensitivityAssessment(true, SensitivityDetectionSource.RuleBased)
            : SensitivityAssessment.NotSensitive;
    }
}
