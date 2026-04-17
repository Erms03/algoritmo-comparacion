namespace DiagramComparer.Api.Contracts;

public sealed record MergeResolveRawRequest
{
    public RawDiagramContract? Base { get; init; }

    public RawDiagramContract? Left { get; init; }

    public RawDiagramContract? Right { get; init; }

    public List<ConflictResolutionChoiceContract> NodeChoices { get; init; } = [];

    public List<ConflictResolutionChoiceContract> EdgeChoices { get; init; } = [];
}
