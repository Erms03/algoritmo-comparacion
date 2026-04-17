namespace DiagramComparer.Core.Models;

public sealed record EdgeMergeConflict(
    string ElementKey,
    string Reason,
    DiagramEdge? BaseEdge,
    DiagramEdge? LeftEdge,
    DiagramEdge? RightEdge,
    IReadOnlyCollection<PropertyChange> Differences,
    IReadOnlyCollection<ConflictResolutionOption> Options);
