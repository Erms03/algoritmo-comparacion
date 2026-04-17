namespace DiagramComparer.Core.Models;

public sealed record DiagramMergeResolutionResult
{
    public NormalizedDiagram ResolvedDiagram { get; init; } = new();

    public IReadOnlyCollection<AppliedConflictResolution> AppliedNodeResolutions { get; init; } = [];

    public IReadOnlyCollection<AppliedConflictResolution> AppliedEdgeResolutions { get; init; } = [];

    public IReadOnlyCollection<NodeMergeConflict> RemainingNodeConflicts { get; init; } = [];

    public IReadOnlyCollection<EdgeMergeConflict> RemainingEdgeConflicts { get; init; } = [];

    public bool IsFullyResolved => RemainingNodeConflicts.Count == 0 && RemainingEdgeConflicts.Count == 0;
}
