using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;

namespace DiagramComparer.Tests;

public sealed class MergeResolutionServiceTests
{
    private readonly MergeResolutionService _service = new(new MergeAnalysisService(new DiagramComparisonService()));

    [Fact]
    public void Resolve_ShouldApplyNodeChoiceAndReturnResolvedDiagram()
    {
        var @base = new NormalizedDiagram
        {
            Nodes = [new DiagramNode { Id = "api", Type = "Service", Label = "API" }]
        };

        var left = new NormalizedDiagram
        {
            Nodes = [new DiagramNode { Id = "api", Type = "Service", Label = "API Gateway" }]
        };

        var right = new NormalizedDiagram
        {
            Nodes = [new DiagramNode { Id = "api", Type = "Service", Label = "Public API" }]
        };

        var result = _service.Resolve(
            @base,
            left,
            right,
            [new ConflictResolutionChoice("node:id:api", MergeResolutionStrategy.KeepRight)],
            []);

        Assert.True(result.IsFullyResolved);
        var resolvedNode = Assert.Single(result.ResolvedDiagram.Nodes);
        Assert.Equal("Public API", resolvedNode.Label);
        var applied = Assert.Single(result.AppliedNodeResolutions);
        Assert.Equal(MergeResolutionStrategy.KeepRight, applied.Strategy);
    }

    [Fact]
    public void Resolve_ShouldLeaveConflictPending_WhenNoChoiceIsProvided()
    {
        var @base = new NormalizedDiagram
        {
            Nodes = [new DiagramNode { Id = "api", Type = "Service", Label = "API" }]
        };

        var left = new NormalizedDiagram
        {
            Nodes = [new DiagramNode { Id = "api", Type = "Service", Label = "API Gateway" }]
        };

        var right = new NormalizedDiagram
        {
            Nodes = [new DiagramNode { Id = "api", Type = "Service", Label = "Public API" }]
        };

        var result = _service.Resolve(@base, left, right, [], []);

        Assert.False(result.IsFullyResolved);
        Assert.Single(result.RemainingNodeConflicts);
    }

    [Fact]
    public void ResolveUsingRecommendations_ShouldApplyRecommendedConflictChoices()
    {
        var @base = new NormalizedDiagram
        {
            Nodes = [new DiagramNode { Id = "api", Type = "Service", Label = "API" }]
        };

        var left = new NormalizedDiagram
        {
            Nodes = []
        };

        var right = new NormalizedDiagram
        {
            Nodes = [new DiagramNode { Id = "api", Type = "Service", Label = "Public API" }]
        };

        var result = _service.ResolveUsingRecommendations(@base, left, right);

        Assert.True(result.IsFullyResolved);
        var resolvedNode = Assert.Single(result.ResolvedDiagram.Nodes);
        Assert.Equal("Public API", resolvedNode.Label);
        var applied = Assert.Single(result.AppliedNodeResolutions);
        Assert.Equal(MergeResolutionStrategy.KeepRight, applied.Strategy);
    }

    [Fact]
    public void Resolve_ShouldApplyNodeChoicesPerProperty()
    {
        var @base = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Id = "api",
                    Type = "Service",
                    Label = "API",
                    Properties = new Dictionary<string, string?> { ["protocol"] = "http" }
                }
            ]
        };

        var left = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Id = "api",
                    Type = "Service",
                    Label = "API Gateway",
                    Properties = new Dictionary<string, string?> { ["protocol"] = "grpc" }
                }
            ]
        };

        var right = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Id = "api",
                    Type = "Service",
                    Label = "Public API",
                    Properties = new Dictionary<string, string?> { ["protocol"] = "https" }
                }
            ]
        };

        var result = _service.Resolve(
            @base,
            left,
            right,
            [
                new ConflictResolutionChoice("node:id:api", MergeResolutionStrategy.KeepLeft, "label"),
                new ConflictResolutionChoice("node:id:api", MergeResolutionStrategy.KeepRight, "properties.protocol")
            ],
            []);

        Assert.True(result.IsFullyResolved);
        var resolvedNode = Assert.Single(result.ResolvedDiagram.Nodes);
        Assert.Equal("API Gateway", resolvedNode.Label);
        Assert.Equal("https", resolvedNode.Properties["protocol"]);
        Assert.Equal(2, result.AppliedNodeResolutions.Count);
        Assert.Contains(result.AppliedNodeResolutions, resolution => resolution.PropertyName == "label" && resolution.Strategy == MergeResolutionStrategy.KeepLeft);
        Assert.Contains(result.AppliedNodeResolutions, resolution => resolution.PropertyName == "properties.protocol" && resolution.Strategy == MergeResolutionStrategy.KeepRight);
    }

    [Fact]
    public void Resolve_ShouldKeepConflictPending_WhenPropertyChoicesAreIncomplete()
    {
        var @base = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Id = "api",
                    Type = "Service",
                    Label = "API",
                    Properties = new Dictionary<string, string?> { ["protocol"] = "http" }
                }
            ]
        };

        var left = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Id = "api",
                    Type = "Service",
                    Label = "API Gateway",
                    Properties = new Dictionary<string, string?> { ["protocol"] = "grpc" }
                }
            ]
        };

        var right = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Id = "api",
                    Type = "Service",
                    Label = "Public API",
                    Properties = new Dictionary<string, string?> { ["protocol"] = "https" }
                }
            ]
        };

        var result = _service.Resolve(
            @base,
            left,
            right,
            [new ConflictResolutionChoice("node:id:api", MergeResolutionStrategy.KeepLeft, "label")],
            []);

        Assert.False(result.IsFullyResolved);
        Assert.Single(result.RemainingNodeConflicts);
    }

    [Fact]
    public void Resolve_ShouldApplyEdgeChoicesPerProperty()
    {
        var @base = new NormalizedDiagram
        {
            Edges =
            [
                new DiagramEdge
                {
                    Id = "edge-1",
                    SourceId = "api",
                    TargetId = "db",
                    Type = "Connection",
                    Label = "reads",
                    Properties = new Dictionary<string, string?> { ["protocol"] = "http" }
                }
            ]
        };

        var left = new NormalizedDiagram
        {
            Edges =
            [
                new DiagramEdge
                {
                    Id = "edge-1",
                    SourceId = "api",
                    TargetId = "db",
                    Type = "Connection",
                    Label = "reads async",
                    Properties = new Dictionary<string, string?> { ["protocol"] = "grpc" }
                }
            ]
        };

        var right = new NormalizedDiagram
        {
            Edges =
            [
                new DiagramEdge
                {
                    Id = "edge-1",
                    SourceId = "api",
                    TargetId = "db",
                    Type = "Connection",
                    Label = "reads secure",
                    Properties = new Dictionary<string, string?> { ["protocol"] = "https" }
                }
            ]
        };

        var result = _service.Resolve(
            @base,
            left,
            right,
            [],
            [
                new ConflictResolutionChoice("edge:id:edge-1", MergeResolutionStrategy.KeepLeft, "label"),
                new ConflictResolutionChoice("edge:id:edge-1", MergeResolutionStrategy.KeepRight, "properties.protocol")
            ]);

        Assert.True(result.IsFullyResolved);
        var resolvedEdge = Assert.Single(result.ResolvedDiagram.Edges);
        Assert.Equal("reads async", resolvedEdge.Label);
        Assert.Equal("https", resolvedEdge.Properties["protocol"]);
        Assert.Equal(2, result.AppliedEdgeResolutions.Count);
    }
}
