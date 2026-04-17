using DiagramComparer.Core.Normalization;

namespace DiagramComparer.Tests;

public sealed class NormalizedXmlDiagramNormalizerTests
{
    private readonly NormalizedXmlDiagramNormalizer _normalizer = new();

    [Fact]
    public void Normalize_ShouldParseNormalizedXmlDiagram()
    {
        const string content = """
            <diagram id="sample" type="architecture">
              <nodes>
                <node id="api" type="service" label="API">
                  <properties>
                    <property name="language" value="C#" />
                  </properties>
                </node>
              </nodes>
              <edges>
                <edge id="e1" sourceId="api" targetId="db" type="connection" label="stores">
                  <properties>
                    <property name="protocol" value="tcp" />
                  </properties>
                </edge>
              </edges>
            </diagram>
            """;

        var result = _normalizer.Normalize(content);

        Assert.Equal("sample", result.DiagramId);
        Assert.Single(result.Nodes);
        Assert.Single(result.Edges);
        Assert.Equal("C#", result.Nodes.Single().Properties["language"]);
        Assert.Equal("tcp", result.Edges.Single().Properties["protocol"]);
    }
}
