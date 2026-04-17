using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Services;

public interface IMergeAnalysisService
{
    DiagramMergeAnalysisResult Analyze(NormalizedDiagram @base, NormalizedDiagram left, NormalizedDiagram right);
}
