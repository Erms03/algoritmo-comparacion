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
}
