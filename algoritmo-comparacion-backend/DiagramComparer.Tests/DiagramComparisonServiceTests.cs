using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;

namespace DiagramComparer.Tests;

public sealed class DiagramComparisonServiceTests
{
    private readonly DiagramComparisonService _service = new();

    [Fact]
    public void Compare_ShouldDetectAddedNode()
    {
        var left = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode { Id = "n1", Type = "Service", Label = "Auth" }
            ]
        };

        var right = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode { Id = "n1", Type = "Service", Label = "Auth" },
                new DiagramNode { Id = "n2", Type = "Database", Label = "UsersDb" }
            ]
        };

        var result = _service.Compare(left, right);

        Assert.Single(result.AddedNodes);
        Assert.Equal("n2", result.AddedNodes.Single().Id);
        Assert.Empty(result.RemovedNodes);
        Assert.Empty(result.ModifiedNodes);
    }

    [Fact]
    public void Compare_ShouldDetectModifiedNodeProperties()
    {
        var left = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Id = "n1",
                    Type = "Service",
                    Label = "Auth",
                    Properties = new Dictionary<string, string?> { ["Version"] = "1.0" }
                }
            ]
        };

        var right = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Id = "n1",
                    Type = "Service",
                    Label = "Authentication",
                    Properties = new Dictionary<string, string?> { ["Version"] = "2.0" }
                }
            ]
        };

        var result = _service.Compare(left, right);

        var modifiedNode = Assert.Single(result.ModifiedNodes);
        Assert.Contains(modifiedNode.Changes, change => change.PropertyName == "Label");
        Assert.Contains(modifiedNode.Changes, change => change.PropertyName == "Version");
    }

    [Fact]
    public void Compare_ShouldDetectRemovedEdge()
    {
        var left = new NormalizedDiagram
        {
            Edges =
            [
                new DiagramEdge
                {
                    Id = "e1",
                    SourceId = "n1",
                    TargetId = "n2",
                    Type = "Connection",
                    Label = "Calls"
                }
            ]
        };

        var right = new NormalizedDiagram();

        var result = _service.Compare(left, right);

        var removedEdge = Assert.Single(result.RemovedEdges);
        Assert.Equal("e1", removedEdge.Id);
        Assert.Empty(result.AddedEdges);
        Assert.Empty(result.ModifiedEdges);
    }
}
