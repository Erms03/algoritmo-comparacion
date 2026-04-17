namespace DiagramComparer.Core.Models;

public sealed record DiagramEdge
{
    public string Id { get; init; } = string.Empty;

    public string SourceId { get; init; } = string.Empty;

    public string TargetId { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;

    public string? Label { get; init; }

    public Dictionary<string, string?> Properties { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
