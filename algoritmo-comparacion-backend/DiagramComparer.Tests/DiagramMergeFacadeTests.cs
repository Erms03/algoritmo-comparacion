using DiagramComparer.Core.Application;
using DiagramComparer.Core.Exceptions;
using DiagramComparer.Core.Factories;
using DiagramComparer.Core.Models;
using DiagramComparer.Core.Normalization;
using DiagramComparer.Core.Services;

namespace DiagramComparer.Tests;

public sealed class DiagramMergeFacadeTests
{
    private readonly IDiagramMergeFacade _facade = new DiagramMergeFacade(
        new DiagramNormalizerFactory(
        [
            new NormalizedJsonDiagramNormalizer(),
            new NormalizedXmlDiagramNormalizer(),
            new GraphMlDiagramNormalizer()
        ]),
        new MergeAnalysisService(new DiagramComparisonService()));

    [Fact]
    public void AnalyzeRaw_ShouldNormalizeAndAnalyzeMerge()
    {
        const string baseContent = """
            {
              "diagramId": "base",
              "nodes": [
                {
                  "id": "api",
                  "type": "service",
                  "label": "API"
                }
              ],
              "edges": []
            }
            """;

        const string leftContent = """
            {
              "diagramId": "left",
              "nodes": [
                {
                  "id": "api",
                  "type": "service",
                  "label": "API Gateway"
                }
              ],
              "edges": []
            }
            """;

        const string rightContent = """
            {
              "diagramId": "right",
              "nodes": [
                {
                  "id": "api",
                  "type": "service",
                  "label": "API"
                }
              ],
              "edges": []
            }
            """;

        var result = _facade.Analyze(
            new RawDiagramInput { Format = "normalized-json", Content = baseContent },
            new RawDiagramInput { Format = "normalized-json", Content = leftContent },
            new RawDiagramInput { Format = "normalized-json", Content = rightContent });

        Assert.False(result.HasConflicts);
        var mergedNode = Assert.Single(result.MergedDiagram.Nodes);
        Assert.Equal("API Gateway", mergedNode.Label);
    }

    [Fact]
    public void AnalyzeRaw_ShouldNormalizeGraphMlBeforeMerge()
    {
        const string baseContent = """
            <?xml version="1.0" encoding="UTF-8"?>
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <graph id="base" edgedefault="directed">
                <node id="api">
                  <data key="type">service</data>
                  <data key="label">Auth</data>
                  <data key="role">Gateway</data>
                </node>
              </graph>
            </graphml>
            """;

        const string leftContent = """
            <?xml version="1.0" encoding="UTF-8"?>
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <graph id="left" edgedefault="directed">
                <node id="gateway">
                  <data key="type">service</data>
                  <data key="label">Authentication</data>
                  <data key="role">Gateway</data>
                </node>
              </graph>
            </graphml>
            """;

        const string rightContent = """
            <?xml version="1.0" encoding="UTF-8"?>
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <graph id="right" edgedefault="directed">
                <node id="api">
                  <data key="type">service</data>
                  <data key="label">Auth</data>
                  <data key="role">Gateway</data>
                </node>
              </graph>
            </graphml>
            """;

        var result = _facade.Analyze(
            new RawDiagramInput { Format = "graphml", Content = baseContent },
            new RawDiagramInput { Format = "graphml", Content = leftContent },
            new RawDiagramInput { Format = "graphml", Content = rightContent });

        Assert.False(result.HasConflicts);
        var mergedNode = Assert.Single(result.MergedDiagram.Nodes);
        Assert.Equal("gateway", mergedNode.Id);
        Assert.Equal("Authentication", mergedNode.Label);
    }

    [Fact]
    public void AnalyzeRaw_ShouldFailForUnsupportedFormat()
    {
        var action = () => _facade.Analyze(
            new RawDiagramInput { Format = "bpmn", Content = "<bpmn />" },
            new RawDiagramInput { Format = "normalized-json", Content = """{ "nodes": [], "edges": [] }""" },
            new RawDiagramInput { Format = "normalized-json", Content = """{ "nodes": [], "edges": [] }""" });

        var exception = Assert.Throws<UnsupportedDiagramFormatException>(action);
        Assert.Equal("bpmn", exception.Format);
    }
}
