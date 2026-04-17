using DiagramComparer.Core.Factories;
using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;

namespace DiagramComparer.Core.Application;

public sealed class DiagramMergeFacade(
    IDiagramNormalizerFactory normalizerFactory,
    IMergeAnalysisService mergeAnalysisService) : IDiagramMergeFacade
{
    public DiagramMergeAnalysisResult Analyze(NormalizedDiagram @base, NormalizedDiagram left, NormalizedDiagram right) =>
        mergeAnalysisService.Analyze(@base, left, right);

    public DiagramMergeAnalysisResult Analyze(RawDiagramInput @base, RawDiagramInput left, RawDiagramInput right)
    {
        ArgumentNullException.ThrowIfNull(@base);
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var baseNormalizer = normalizerFactory.Resolve(@base.Format);
        var leftNormalizer = normalizerFactory.Resolve(left.Format);
        var rightNormalizer = normalizerFactory.Resolve(right.Format);

        var normalizedBase = baseNormalizer.Normalize(@base.Content);
        var normalizedLeft = leftNormalizer.Normalize(left.Content);
        var normalizedRight = rightNormalizer.Normalize(right.Content);

        return mergeAnalysisService.Analyze(normalizedBase, normalizedLeft, normalizedRight);
    }
}
