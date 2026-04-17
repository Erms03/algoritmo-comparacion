namespace DiagramComparer.Core.Models;

public sealed record OperationHistoryMetrics
{
    public double? SimilarityScore { get; init; }

    public int? AddedNodes { get; init; }

    public int? RemovedNodes { get; init; }

    public int? ModifiedNodes { get; init; }

    public int? AddedEdges { get; init; }

    public int? RemovedEdges { get; init; }

    public int? ModifiedEdges { get; init; }

    public bool? HasConflicts { get; init; }

    public bool? IsFullyResolved { get; init; }

    public int? NodeConflicts { get; init; }

    public int? EdgeConflicts { get; init; }

    public int? AppliedNodeResolutions { get; init; }

    public int? AppliedEdgeResolutions { get; init; }
}
