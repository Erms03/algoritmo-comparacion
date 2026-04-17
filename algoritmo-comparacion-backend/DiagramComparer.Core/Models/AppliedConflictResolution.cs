namespace DiagramComparer.Core.Models;

public sealed record AppliedConflictResolution(
    string ElementKey,
    MergeResolutionStrategy Strategy,
    string? PropertyName = null);
