namespace DiagramComparer.Core.Models;

public sealed record ModifiedNode(
    string MatchKey,
    DiagramNode Left,
    DiagramNode Right,
    IReadOnlyCollection<PropertyChange> Changes);
