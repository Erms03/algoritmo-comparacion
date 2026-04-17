namespace DiagramComparer.Core.Models;

public sealed record DiagramComparisonResult
{
    public IReadOnlyCollection<MatchedNode> MatchedNodes { get; init; } = [];

    public IReadOnlyCollection<DiagramNode> AddedNodes { get; init; } = [];

    public IReadOnlyCollection<DiagramNode> RemovedNodes { get; init; } = [];

    public IReadOnlyCollection<ModifiedNode> ModifiedNodes { get; init; } = [];

    public IReadOnlyCollection<MatchedEdge> MatchedEdges { get; init; } = [];

    public IReadOnlyCollection<DiagramEdge> AddedEdges { get; init; } = [];

    public IReadOnlyCollection<DiagramEdge> RemovedEdges { get; init; } = [];

    public IReadOnlyCollection<ModifiedEdge> ModifiedEdges { get; init; } = [];

    public double SimilarityScore { get; init; }
}
