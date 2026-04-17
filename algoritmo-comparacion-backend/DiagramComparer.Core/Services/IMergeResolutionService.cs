using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Services;

public interface IMergeResolutionService
{
    DiagramMergeResolutionResult Resolve(
        NormalizedDiagram @base,
        NormalizedDiagram left,
        NormalizedDiagram right,
        IReadOnlyCollection<ConflictResolutionChoice> nodeChoices,
        IReadOnlyCollection<ConflictResolutionChoice> edgeChoices);

    DiagramMergeResolutionResult ResolveUsingRecommendations(
        NormalizedDiagram @base,
        NormalizedDiagram left,
        NormalizedDiagram right);
}
