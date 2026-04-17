namespace DiagramComparer.Core.Models;

public sealed record MatchedNode(
    string MatchKey,
    MatchType MatchType,
    double Score,
    DiagramNode Left,
    DiagramNode Right);
