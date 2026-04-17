namespace DiagramComparer.Api.Contracts;

public sealed record ConflictResolutionChoiceContract
{
    public string ElementKey { get; init; } = string.Empty;

    public string Strategy { get; init; } = string.Empty;

    public string? PropertyName { get; init; }
}
