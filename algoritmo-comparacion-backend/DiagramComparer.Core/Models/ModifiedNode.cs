namespace DiagramComparer.Core.Models;

public sealed record ModifiedNode(
    string MatchKey,
    MatchType MatchType,
    double Score,
    DiagramNode Left,
    DiagramNode Right,
    IReadOnlyCollection<PropertyChange> Changes);
