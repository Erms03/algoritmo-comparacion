using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Application;

public interface IDiagramComparisonFacade
{
    DiagramComparisonResult Compare(NormalizedDiagram left, NormalizedDiagram right);

    DiagramComparisonResult Compare(RawDiagramInput left, RawDiagramInput right);
}
