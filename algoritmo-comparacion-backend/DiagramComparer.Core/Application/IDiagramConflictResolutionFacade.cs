using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Application;

public interface IDiagramConflictResolutionFacade
{
    DiagramMergeResolutionResult Resolve(
        NormalizedDiagram @base,
        NormalizedDiagram left,
        NormalizedDiagram right,
        IReadOnlyCollection<ConflictResolutionChoice> nodeChoices,
        IReadOnlyCollection<ConflictResolutionChoice> edgeChoices);

    DiagramMergeResolutionResult Resolve(
        RawDiagramInput @base,
        RawDiagramInput left,
        RawDiagramInput right,
        IReadOnlyCollection<ConflictResolutionChoice> nodeChoices,
        IReadOnlyCollection<ConflictResolutionChoice> edgeChoices);

    DiagramMergeResolutionResult ResolveUsingRecommendations(
        NormalizedDiagram @base,
        NormalizedDiagram left,
        NormalizedDiagram right);

    DiagramMergeResolutionResult ResolveUsingRecommendations(
        RawDiagramInput @base,
        RawDiagramInput left,
        RawDiagramInput right);
}
