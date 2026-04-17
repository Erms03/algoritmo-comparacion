namespace DiagramComparer.Core.Models;

public sealed record NormalizedDiagram
{
    public string? DiagramId { get; init; }

    public string? DiagramType { get; init; }

    public List<DiagramNode> Nodes { get; init; } = [];

    public List<DiagramEdge> Edges { get; init; } = [];
}
