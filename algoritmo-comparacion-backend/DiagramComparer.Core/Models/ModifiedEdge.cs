namespace DiagramComparer.Core.Models;

public sealed record ModifiedEdge(
    string MatchKey,
    DiagramEdge Left,
    DiagramEdge Right,
    IReadOnlyCollection<PropertyChange> Changes);
