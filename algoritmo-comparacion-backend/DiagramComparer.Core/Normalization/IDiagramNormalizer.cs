using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Normalization;

public interface IDiagramNormalizer
{
    bool CanHandle(string format);

    NormalizedDiagram Normalize(string content);
}
