using DiagramComparer.Core.Factories;
using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;

namespace DiagramComparer.Core.Application;

public sealed class DiagramConflictResolutionFacade(
    IDiagramNormalizerFactory normalizerFactory,
    IMergeResolutionService mergeResolutionService) : IDiagramConflictResolutionFacade
{
    public DiagramMergeResolutionResult Resolve(
        NormalizedDiagram @base,
        NormalizedDiagram left,
        NormalizedDiagram right,
        IReadOnlyCollection<ConflictResolutionChoice> nodeChoices,
        IReadOnlyCollection<ConflictResolutionChoice> edgeChoices) =>
        mergeResolutionService.Resolve(@base, left, right, nodeChoices, edgeChoices);

    public DiagramMergeResolutionResult Resolve(
        RawDiagramInput @base,
        RawDiagramInput left,
        RawDiagramInput right,
        IReadOnlyCollection<ConflictResolutionChoice> nodeChoices,
        IReadOnlyCollection<ConflictResolutionChoice> edgeChoices)
    {
        ArgumentNullException.ThrowIfNull(@base);
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var normalizedBase = normalizerFactory.Resolve(@base.Format).Normalize(@base.Content);
        var normalizedLeft = normalizerFactory.Resolve(left.Format).Normalize(left.Content);
        var normalizedRight = normalizerFactory.Resolve(right.Format).Normalize(right.Content);

        return mergeResolutionService.Resolve(normalizedBase, normalizedLeft, normalizedRight, nodeChoices, edgeChoices);
    }

    public DiagramMergeResolutionResult ResolveUsingRecommendations(
        NormalizedDiagram @base,
        NormalizedDiagram left,
        NormalizedDiagram right) =>
        mergeResolutionService.ResolveUsingRecommendations(@base, left, right);

    public DiagramMergeResolutionResult ResolveUsingRecommendations(
        RawDiagramInput @base,
        RawDiagramInput left,
        RawDiagramInput right)
    {
        ArgumentNullException.ThrowIfNull(@base);
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var normalizedBase = normalizerFactory.Resolve(@base.Format).Normalize(@base.Content);
        var normalizedLeft = normalizerFactory.Resolve(left.Format).Normalize(left.Content);
        var normalizedRight = normalizerFactory.Resolve(right.Format).Normalize(right.Content);

        return mergeResolutionService.ResolveUsingRecommendations(normalizedBase, normalizedLeft, normalizedRight);
    }
}
