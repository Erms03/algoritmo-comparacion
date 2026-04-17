namespace DiagramComparer.Core.Models;

public sealed record ConflictResolutionOption(
    MergeResolutionStrategy Strategy,
    string Description,
    bool IsRecommended);
