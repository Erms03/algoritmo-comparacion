namespace DiagramComparer.Core.Models;

public sealed record ConflictResolutionChoice(
    string ElementKey,
    MergeResolutionStrategy Strategy,
    string? PropertyName = null);
