using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;

namespace DiagramComparer.Tests;

public sealed class MergeAnalysisServiceTests
{
    private readonly MergeAnalysisService _service = new(new DiagramComparisonService());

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
        Assert.Contains(conflict.Differences, change => change.PropertyName == "label" && change.LeftValue == "API Gateway" && change.RightValue == "Public API");
        Assert.Contains(conflict.Options, option => option.Strategy == MergeResolutionStrategy.KeepLeft);
        Assert.Contains(conflict.Options, option => option.Strategy == MergeResolutionStrategy.KeepRight);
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
    public void Analyze_ShouldAutoMergeNode_WhenBranchesChangeDifferentFields()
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
                    Properties = new Dictionary<string, string?> { ["language"] = "C#" }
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
                    Properties = new Dictionary<string, string?> { ["language"] = "C#" }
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
                    Label = "API",
                    Properties = new Dictionary<string, string?> { ["language"] = "C#", ["framework"] = ".NET" }
                }
            ]
        };

        var result = _service.Analyze(@base, left, right);

        Assert.False(result.HasConflicts);
        var mergedNode = Assert.Single(result.MergedDiagram.Nodes);
        Assert.Equal("API Gateway", mergedNode.Label);
        Assert.Equal(".NET", mergedNode.Properties["framework"]);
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

    [Fact]
    public void Analyze_ShouldDescribeEdgeConflictDifferences()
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

        var result = _service.Analyze(@base, left, right);

        Assert.True(result.HasConflicts);
        var conflict = Assert.Single(result.EdgeConflicts);
        Assert.Contains(conflict.Differences, change => change.PropertyName == "label" && change.LeftValue == "reads async" && change.RightValue == "reads secure");
        Assert.Contains(conflict.Differences, change => change.PropertyName == "properties.protocol" && change.LeftValue == "grpc" && change.RightValue == "https");
    }

    [Fact]
    public void Analyze_ShouldAutoMergeEdge_WhenBranchesChangeDifferentFields()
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
                    Label = "reads data",
                    Properties = new Dictionary<string, string?> { ["protocol"] = "http" }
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
                    Label = "reads",
                    Properties = new Dictionary<string, string?> { ["protocol"] = "http", ["transport"] = "https" }
                }
            ]
        };

        var result = _service.Analyze(@base, left, right);

        Assert.False(result.HasConflicts);
        var mergedEdge = Assert.Single(result.MergedDiagram.Edges);
        Assert.Equal("reads data", mergedEdge.Label);
        Assert.Equal("https", mergedEdge.Properties["transport"]);
    }

    [Fact]
    public void Analyze_ShouldAutoMergeSemanticNodeChange_WhenBranchKeepsMeaningButChangesId()
    {
        var @base = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Id = "api",
                    Type = "Service",
                    Label = "Auth",
                    Properties = new Dictionary<string, string?> { ["Role"] = "Gateway" }
                }
            ]
        };

        var left = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Id = "gateway",
                    Type = "Service",
                    Label = "Authentication",
                    Properties = new Dictionary<string, string?> { ["Role"] = "Gateway" }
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
                    Label = "Auth",
                    Properties = new Dictionary<string, string?> { ["Role"] = "Gateway" }
                }
            ]
        };

        var result = _service.Analyze(@base, left, right);

        Assert.False(result.HasConflicts);
        var mergedNode = Assert.Single(result.MergedDiagram.Nodes);
        Assert.Equal("gateway", mergedNode.Id);
        Assert.Equal("Authentication", mergedNode.Label);
    }

    [Fact]
    public void Analyze_ShouldAutoMergeSemanticEdgeChange_WhenBranchChangesEndpointIdsConsistently()
    {
        var @base = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode { Id = "api", Type = "Service", Label = "Auth", Properties = new Dictionary<string, string?> { ["Role"] = "Gateway" } },
                new DiagramNode { Id = "db", Type = "Database", Label = "UsersDb", Properties = new Dictionary<string, string?> { ["Engine"] = "MongoDB" } }
            ],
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
            Nodes =
            [
                new DiagramNode { Id = "gateway", Type = "Service", Label = "Authentication", Properties = new Dictionary<string, string?> { ["Role"] = "Gateway" } },
                new DiagramNode { Id = "store", Type = "Database", Label = "UserStore", Properties = new Dictionary<string, string?> { ["Engine"] = "MongoDB" } }
            ],
            Edges =
            [
                new DiagramEdge
                {
                    Id = "edge-new",
                    SourceId = "gateway",
                    TargetId = "store",
                    Type = "Connection",
                    Label = "reads data"
                }
            ]
        };

        var right = new NormalizedDiagram
        {
            Nodes = @base.Nodes,
            Edges = @base.Edges
        };

        var result = _service.Analyze(@base, left, right);

        Assert.False(result.HasConflicts);
        var mergedEdge = Assert.Single(result.MergedDiagram.Edges);
        Assert.Equal("edge-new", mergedEdge.Id);
        Assert.Equal("gateway", mergedEdge.SourceId);
        Assert.Equal("store", mergedEdge.TargetId);
        Assert.Equal("reads data", mergedEdge.Label);
    }
}
