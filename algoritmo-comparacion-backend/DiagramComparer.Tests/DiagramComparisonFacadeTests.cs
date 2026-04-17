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
            new RawDiagramInput { Format = "graphml", Content = "<graphml />" },
            new RawDiagramInput { Format = "normalized-json", Content = """{ "nodes": [], "edges": [] }""" });

        var exception = Assert.Throws<UnsupportedDiagramFormatException>(action);
        Assert.Equal("graphml", exception.Format);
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
}
