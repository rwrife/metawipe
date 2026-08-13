namespace Metawipe.Core.Models;

/// <summary>
/// Indicates which detector(s) marked a metadata field as sensitive.
/// </summary>
[Flags]
public enum SensitivityDetectionSource
{
    None = 0,
    RuleBased = 1,
    Ai = 2,
}
