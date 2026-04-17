using DiagramComparer.Core.Normalization;

namespace DiagramComparer.Tests;

public sealed class NormalizedJsonDiagramNormalizerTests
{
    private readonly NormalizedJsonDiagramNormalizer _normalizer = new();

    [Fact]
    public void Normalize_ShouldParseNormalizedDiagram()
    {
        const string content = """
            {
              "diagramId": "sample",
              "diagramType": "architecture",
              "nodes": [
                {
                  "id": "api",
                  "type": "service",
                  "label": "API"
                }
              ],
              "edges": [
                {
                  "id": "e1",
                  "sourceId": "api",
                  "targetId": "db",
                  "type": "connection"
                }
              ]
            }
            """;

        var result = _normalizer.Normalize(content);

        Assert.Equal("sample", result.DiagramId);
        Assert.Single(result.Nodes);
        Assert.Single(result.Edges);
    }
}
