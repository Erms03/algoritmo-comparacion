namespace DiagramComparer.Core.Models;

public sealed record RawDiagramInput
{
    public string Format { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;
}
