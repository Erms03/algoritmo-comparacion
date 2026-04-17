using DiagramComparer.Core.Factories;
using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;

namespace DiagramComparer.Core.Application;

public sealed class DiagramComparisonFacade(
    IDiagramNormalizerFactory normalizerFactory,
    IDiagramComparisonService comparisonService) : IDiagramComparisonFacade
{
    public DiagramComparisonResult Compare(NormalizedDiagram left, NormalizedDiagram right) =>
        comparisonService.Compare(left, right);

    public DiagramComparisonResult Compare(RawDiagramInput left, RawDiagramInput right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var leftNormalizer = normalizerFactory.Resolve(left.Format);
        var rightNormalizer = normalizerFactory.Resolve(right.Format);

        var normalizedLeft = leftNormalizer.Normalize(left.Content);
        var normalizedRight = rightNormalizer.Normalize(right.Content);

        return comparisonService.Compare(normalizedLeft, normalizedRight);
    }
}
