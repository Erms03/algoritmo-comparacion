namespace DiagramComparer.Api.Contracts;

public sealed record MergeAnalyzeRawRequest
{
    public RawDiagramContract? Base { get; init; }

    public RawDiagramContract? Left { get; init; }

    public RawDiagramContract? Right { get; init; }
}
