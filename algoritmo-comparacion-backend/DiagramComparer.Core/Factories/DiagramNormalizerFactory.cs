using DiagramComparer.Core.Exceptions;
using DiagramComparer.Core.Normalization;

namespace DiagramComparer.Core.Factories;

public sealed class DiagramNormalizerFactory(IEnumerable<IDiagramNormalizer> normalizers) : IDiagramNormalizerFactory
{
    private readonly IReadOnlyCollection<IDiagramNormalizer> _normalizers = normalizers.ToArray();

    public IDiagramNormalizer Resolve(string format)
    {
        var normalizer = _normalizers.FirstOrDefault(candidate => candidate.CanHandle(format));
        return normalizer ?? throw new UnsupportedDiagramFormatException(format);
    }
}
