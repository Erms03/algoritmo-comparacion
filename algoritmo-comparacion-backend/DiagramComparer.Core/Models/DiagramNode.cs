namespace DiagramComparer.Core.Models;

public sealed record DiagramNode
{
    public string Id { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;

    public string? Label { get; init; }

    public Dictionary<string, string?> Properties { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
