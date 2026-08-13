namespace Metawipe.App.ViewModels;

public sealed class MetadataFieldViewModel
{
    public MetadataFieldViewModel(string name, string value, bool isSensitive, bool isAiDetected)
    {
        Name = name;
        Value = value;
        IsSensitive = isSensitive;
        IsAiDetected = isAiDetected;
    }

    public string Name { get; }

    public string Value { get; }

    public bool IsSensitive { get; }

    public bool IsAiDetected { get; }
}
