namespace DiagramComparer.Core.Models;

public sealed record NodeMergeConflict(
    string ElementKey,
    string Reason,
    DiagramNode? BaseNode,
    DiagramNode? LeftNode,
    DiagramNode? RightNode,
    IReadOnlyCollection<PropertyChange> Differences,
    IReadOnlyCollection<ConflictResolutionOption> Options);
