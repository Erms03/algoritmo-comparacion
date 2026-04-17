using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;

namespace DiagramComparer.Tests;

public sealed class MergeAnalysisServiceTests
{
    private readonly MergeAnalysisService _service = new();

    [Fact]
    public void Analyze_ShouldAutoMerge_WhenOnlyOneBranchChangesNode()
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
            Nodes = [new DiagramNode { Id = "api", Type = "Service", Label = "API" }]
        };

        var result = _service.Analyze(@base, left, right);

        Assert.False(result.HasConflicts);
        var mergedNode = Assert.Single(result.MergedDiagram.Nodes);
        Assert.Equal("API Gateway", mergedNode.Label);
    }

    [Fact]
    public void Analyze_ShouldReportConflict_WhenBothBranchesModifyNodeDifferently()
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

        var result = _service.Analyze(@base, left, right);

        Assert.True(result.HasConflicts);
        var conflict = Assert.Single(result.NodeConflicts);
        Assert.Contains("modified differently", conflict.Reason);
        Assert.Empty(result.MergedDiagram.Nodes);
    }

    [Fact]
    public void Analyze_ShouldReportConflict_WhenNodeIsDeletedInOneBranchAndModifiedInOther()
    {
        var @base = new NormalizedDiagram
        {
            Nodes = [new DiagramNode { Id = "api", Type = "Service", Label = "API" }]
        };

        var left = new NormalizedDiagram();

        var right = new NormalizedDiagram
        {
            Nodes = [new DiagramNode { Id = "api", Type = "Service", Label = "API Gateway" }]
        };

        var result = _service.Analyze(@base, left, right);

        Assert.True(result.HasConflicts);
        var conflict = Assert.Single(result.NodeConflicts);
        Assert.Contains("deleted", conflict.Reason);
    }

    [Fact]
    public void Analyze_ShouldAutoMergeEdge_WhenOnlyOneBranchChangesIt()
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
                    Label = "reads"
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
                    Label = "reads data"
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
                    Label = "reads"
                }
            ]
        };

        var result = _service.Analyze(@base, left, right);

        Assert.False(result.HasConflicts);
        var mergedEdge = Assert.Single(result.MergedDiagram.Edges);
        Assert.Equal("reads data", mergedEdge.Label);
    }
}
