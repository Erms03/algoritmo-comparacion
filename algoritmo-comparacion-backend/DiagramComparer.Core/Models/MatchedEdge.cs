namespace DiagramComparer.Core.Models;

public sealed record MatchedEdge(
    string MatchKey,
    MatchType MatchType,
    double Score,
    DiagramEdge Left,
    DiagramEdge Right);
