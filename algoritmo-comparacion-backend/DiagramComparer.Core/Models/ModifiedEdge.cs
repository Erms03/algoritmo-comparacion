namespace DiagramComparer.Core.Models;

public sealed record ModifiedEdge(
    string MatchKey,
    MatchType MatchType,
    double Score,
    DiagramEdge Left,
    DiagramEdge Right,
    IReadOnlyCollection<PropertyChange> Changes);
