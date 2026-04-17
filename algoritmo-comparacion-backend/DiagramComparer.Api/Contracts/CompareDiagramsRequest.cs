using DiagramComparer.Core.Models;

namespace DiagramComparer.Api.Contracts;

public sealed record CompareDiagramsRequest
{
    public NormalizedDiagram? Left { get; init; }

    public NormalizedDiagram? Right { get; init; }
}
