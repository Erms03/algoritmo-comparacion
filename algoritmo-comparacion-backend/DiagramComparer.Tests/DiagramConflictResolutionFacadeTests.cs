using DiagramComparer.Core.Application;
using DiagramComparer.Core.Exceptions;
using DiagramComparer.Core.Factories;
using DiagramComparer.Core.Models;
using DiagramComparer.Core.Normalization;
using DiagramComparer.Core.Services;

namespace DiagramComparer.Tests;

public sealed class DiagramConflictResolutionFacadeTests
{
    private readonly IDiagramConflictResolutionFacade _facade = new DiagramConflictResolutionFacade(
        new DiagramNormalizerFactory(
        [
            new NormalizedJsonDiagramNormalizer(),
            new NormalizedXmlDiagramNormalizer(),
            new GraphMlDiagramNormalizer()
        ]),
        new MergeResolutionService(new MergeAnalysisService(new DiagramComparisonService())));

    [Fact]
    public void ResolveRaw_ShouldNormalizeAndApplyChoice()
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
                  "label": "Public API"
                }
              ],
              "edges": []
            }
            """;

        var result = _facade.Resolve(
            new RawDiagramInput { Format = "normalized-json", Content = baseContent },
            new RawDiagramInput { Format = "normalized-json", Content = leftContent },
            new RawDiagramInput { Format = "normalized-json", Content = rightContent },
            [new ConflictResolutionChoice("node:id:api", MergeResolutionStrategy.KeepLeft)],
            []);

        Assert.True(result.IsFullyResolved);
        var node = Assert.Single(result.ResolvedDiagram.Nodes);
        Assert.Equal("API Gateway", node.Label);
    }

    [Fact]
    public void ResolveRaw_ShouldFailForUnsupportedFormat()
    {
        var action = () => _facade.Resolve(
            new RawDiagramInput { Format = "bpmn", Content = "<bpmn />" },
            new RawDiagramInput { Format = "normalized-json", Content = """{ "nodes": [], "edges": [] }""" },
            new RawDiagramInput { Format = "normalized-json", Content = """{ "nodes": [], "edges": [] }""" },
            [],
            []);

        var exception = Assert.Throws<UnsupportedDiagramFormatException>(action);
        Assert.Equal("bpmn", exception.Format);
    }

    [Fact]
    public void ResolveRawUsingRecommendations_ShouldNormalizeAndApplySuggestedChoice()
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
              "nodes": [],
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
                  "label": "Public API"
                }
              ],
              "edges": []
            }
            """;

        var result = _facade.ResolveUsingRecommendations(
            new RawDiagramInput { Format = "normalized-json", Content = baseContent },
            new RawDiagramInput { Format = "normalized-json", Content = leftContent },
            new RawDiagramInput { Format = "normalized-json", Content = rightContent });

        Assert.True(result.IsFullyResolved);
        var node = Assert.Single(result.ResolvedDiagram.Nodes);
        Assert.Equal("Public API", node.Label);
    }
}
