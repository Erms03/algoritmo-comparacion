namespace DiagramComparer.Api.Contracts;

public sealed record CompareRawDiagramsRequest
{
    public RawDiagramContract? Left { get; init; }

    public RawDiagramContract? Right { get; init; }
}
