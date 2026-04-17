using DiagramComparer.Core.Normalization;

namespace DiagramComparer.Tests;

public sealed class GraphMlDiagramNormalizerTests
{
    private readonly GraphMlDiagramNormalizer _normalizer = new();

    [Fact]
    public void Normalize_ShouldParseGraphMlDiagram()
    {
        const string content = """
            <?xml version="1.0" encoding="UTF-8"?>
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <graph id="sample" edgedefault="directed">
                <node id="api">
                  <data key="type">service</data>
                  <data key="label">API</data>
                  <data key="language">C#</data>
                </node>
                <edge id="e1" source="api" target="db">
                  <data key="type">connection</data>
                  <data key="label">stores</data>
                  <data key="protocol">tcp</data>
                </edge>
              </graph>
            </graphml>
            """;

        var result = _normalizer.Normalize(content);

        Assert.Equal("sample", result.DiagramId);
        Assert.Equal("directed", result.DiagramType);
        Assert.Single(result.Nodes);
        Assert.Single(result.Edges);
        Assert.Equal("service", result.Nodes.Single().Type);
        Assert.Equal("API", result.Nodes.Single().Label);
        Assert.Equal("C#", result.Nodes.Single().Properties["language"]);
        Assert.Equal("connection", result.Edges.Single().Type);
        Assert.Equal("stores", result.Edges.Single().Label);
        Assert.Equal("tcp", result.Edges.Single().Properties["protocol"]);
    }
}
