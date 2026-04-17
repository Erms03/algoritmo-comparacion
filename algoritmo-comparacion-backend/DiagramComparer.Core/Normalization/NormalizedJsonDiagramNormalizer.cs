using System.Text.Json;
using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Normalization;

public sealed class NormalizedJsonDiagramNormalizer : IDiagramNormalizer
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public bool CanHandle(string format) =>
        string.Equals(format, "normalized-json", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(format, "json", StringComparison.OrdinalIgnoreCase);

    public NormalizedDiagram Normalize(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Diagram content cannot be empty.", nameof(content));
        }

        var normalizedDiagram = JsonSerializer.Deserialize<NormalizedDiagram>(content, SerializerOptions);
        if (normalizedDiagram is null)
        {
            throw new InvalidOperationException("The provided JSON could not be normalized.");
        }

        return normalizedDiagram;
    }
}
