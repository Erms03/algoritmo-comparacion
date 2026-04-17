using DiagramComparer.Core.Application;
using DiagramComparer.Core.Exceptions;
using DiagramComparer.Core.Factories;
using DiagramComparer.Core.Models;
using DiagramComparer.Core.Normalization;
using DiagramComparer.Core.Services;

namespace DiagramComparer.Tests;

public sealed class DiagramComparisonFacadeTests
{
    private readonly IDiagramComparisonFacade _facade = new DiagramComparisonFacade(
        new DiagramNormalizerFactory([new NormalizedJsonDiagramNormalizer()]),
        new DiagramComparisonService());

    [Fact]
    public void CompareRaw_ShouldNormalizeAndCompareJsonPayloads()
    {
        const string leftContent = """
            {
              "diagramId": "left",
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

        const string rightContent = """
            {
              "diagramId": "right",
              "nodes": [
                {
                  "id": "api",
                  "type": "service",
                  "label": "API Gateway"
                },
                {
                  "id": "db",
                  "type": "database",
                  "label": "MongoDB"
                }
              ],
              "edges": []
            }
            """;

        var result = _facade.Compare(
            new RawDiagramInput { Format = "normalized-json", Content = leftContent },
            new RawDiagramInput { Format = "normalized-json", Content = rightContent });

        Assert.Single(result.AddedNodes);
        Assert.Single(result.ModifiedNodes);
    }

    [Fact]
    public void CompareRaw_ShouldFailForUnsupportedFormat()
    {
        var action = () => _facade.Compare(
            new RawDiagramInput { Format = "bpmn", Content = "<bpmn />" },
            new RawDiagramInput { Format = "normalized-json", Content = """{ "nodes": [], "edges": [] }""" });

        var exception = Assert.Throws<UnsupportedDiagramFormatException>(action);
        Assert.Equal("bpmn", exception.Format);
    }

    [Fact]
    public void CompareRaw_ShouldNormalizeAndCompareXmlPayloads()
    {
        var xmlFacade = new DiagramComparisonFacade(
            new DiagramNormalizerFactory([new NormalizedJsonDiagramNormalizer(), new NormalizedXmlDiagramNormalizer()]),
            new DiagramComparisonService());

        const string leftContent = """
            <diagram id="left">
              <nodes>
                <node id="api" type="service" label="API" />
              </nodes>
              <edges />
            </diagram>
            """;

        const string rightContent = """
            <diagram id="right">
              <nodes>
                <node id="api" type="service" label="API Gateway" />
                <node id="db" type="database" label="MongoDB" />
              </nodes>
              <edges />
            </diagram>
            """;

        var result = xmlFacade.Compare(
            new RawDiagramInput { Format = "normalized-xml", Content = leftContent },
            new RawDiagramInput { Format = "normalized-xml", Content = rightContent });

        Assert.Single(result.AddedNodes);
        Assert.Single(result.ModifiedNodes);
    }

    [Fact]
    public void CompareRaw_ShouldNormalizeAndCompareGraphMlPayloads()
    {
        var graphMlFacade = new DiagramComparisonFacade(
            new DiagramNormalizerFactory([new NormalizedJsonDiagramNormalizer(), new NormalizedXmlDiagramNormalizer(), new GraphMlDiagramNormalizer()]),
            new DiagramComparisonService());

        const string leftContent = """
            <?xml version="1.0" encoding="UTF-8"?>
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <graph id="left" edgedefault="directed">
                <node id="api">
                  <data key="type">service</data>
                  <data key="label">API</data>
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
                  <data key="label">API Gateway</data>
                </node>
                <node id="db">
                  <data key="type">database</data>
                  <data key="label">MongoDB</data>
                </node>
              </graph>
            </graphml>
            """;

        var result = graphMlFacade.Compare(
            new RawDiagramInput { Format = "graphml", Content = leftContent },
            new RawDiagramInput { Format = "graphml", Content = rightContent });

        Assert.Single(result.AddedNodes);
        Assert.Single(result.ModifiedNodes);
    }
}
