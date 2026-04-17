namespace DiagramComparer.Api.Contracts;

public sealed record RawDiagramContract
{
    public string Format { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;
}
