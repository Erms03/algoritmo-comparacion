using DiagramComparer.Core.Normalization;

namespace DiagramComparer.Core.Factories;

public interface IDiagramNormalizerFactory
{
    IDiagramNormalizer Resolve(string format);
}
