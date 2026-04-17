namespace DiagramComparer.Core.Models;

public sealed record DiagramMergeAnalysisResult
{
    public NormalizedDiagram MergedDiagram { get; init; } = new();

    public IReadOnlyCollection<NodeMergeConflict> NodeConflicts { get; init; } = [];

    public IReadOnlyCollection<EdgeMergeConflict> EdgeConflicts { get; init; } = [];

    public bool HasConflicts => NodeConflicts.Count > 0 || EdgeConflicts.Count > 0;
}
