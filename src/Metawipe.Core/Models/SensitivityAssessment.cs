namespace Metawipe.Core.Models;

/// <summary>
/// Result of sensitivity classification for a single metadata field.
/// </summary>
public readonly record struct SensitivityAssessment(bool IsSensitive, SensitivityDetectionSource Source)
{
    public static SensitivityAssessment NotSensitive => new(false, SensitivityDetectionSource.None);
}
