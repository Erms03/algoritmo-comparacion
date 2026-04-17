using DiagramComparer.Core.Models;

namespace DiagramComparer.Api.Contracts;

public sealed record MergeAnalyzeRequest
{
    public NormalizedDiagram? Base { get; init; }

    public NormalizedDiagram? Left { get; init; }

    public NormalizedDiagram? Right { get; init; }
}
