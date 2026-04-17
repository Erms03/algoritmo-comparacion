using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Application;

public interface IDiagramMergeFacade
{
    DiagramMergeAnalysisResult Analyze(NormalizedDiagram @base, NormalizedDiagram left, NormalizedDiagram right);

    DiagramMergeAnalysisResult Analyze(RawDiagramInput @base, RawDiagramInput left, RawDiagramInput right);
}
