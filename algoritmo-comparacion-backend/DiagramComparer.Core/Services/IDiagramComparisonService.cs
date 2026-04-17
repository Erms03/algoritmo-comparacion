using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Services;

public interface IDiagramComparisonService
{
    DiagramComparisonResult Compare(NormalizedDiagram left, NormalizedDiagram right);
}
