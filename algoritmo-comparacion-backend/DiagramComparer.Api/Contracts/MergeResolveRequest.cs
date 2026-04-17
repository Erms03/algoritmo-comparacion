using DiagramComparer.Core.Models;

namespace DiagramComparer.Api.Contracts;

public sealed record MergeResolveRequest
{
    public NormalizedDiagram? Base { get; init; }

    public NormalizedDiagram? Left { get; init; }

    public NormalizedDiagram? Right { get; init; }

    public List<ConflictResolutionChoiceContract> NodeChoices { get; init; } = [];

    public List<ConflictResolutionChoiceContract> EdgeChoices { get; init; } = [];
}
