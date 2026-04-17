using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;
using ModelMatchType = DiagramComparer.Core.Models.MatchType;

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

        var matchedNode = Assert.Single(result.MatchedNodes);
        Assert.Equal(ModelMatchType.ExactId, matchedNode.MatchType);
        Assert.Equal(1d, matchedNode.Score);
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
        Assert.Equal(ModelMatchType.ExactId, modifiedNode.MatchType);
        Assert.Equal(1d, modifiedNode.Score);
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

    [Fact]
    public void Compare_ShouldTreatAnonymousRenamedNodeAsModified_WhenSemanticEvidenceIsStrong()
    {
        var left = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Type = "Service",
                    Label = "Auth",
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
                    Type = "Service",
                    Label = "Authentication",
                    Properties = new Dictionary<string, string?> { ["Role"] = "Gateway" }
                }
            ]
        };

        var result = _service.Compare(left, right);

        Assert.Empty(result.AddedNodes);
        Assert.Empty(result.RemovedNodes);
        var modifiedNode = Assert.Single(result.ModifiedNodes);
        var matchedNode = Assert.Single(result.MatchedNodes);
        Assert.Contains("node:semantic:", modifiedNode.MatchKey);
        Assert.Equal(ModelMatchType.Semantic, modifiedNode.MatchType);
        Assert.Equal(ModelMatchType.Semantic, matchedNode.MatchType);
        Assert.True(modifiedNode.Score >= 0.65d);
        Assert.Contains(modifiedNode.Changes, change => change.PropertyName == "Label");
    }

    [Fact]
    public void Compare_ShouldKeepAnonymousNodesSeparated_WhenSemanticEvidenceIsWeak()
    {
        var left = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Type = "Service",
                    Label = "Billing",
                    Properties = new Dictionary<string, string?> { ["Role"] = "Payments" }
                }
            ]
        };

        var right = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Type = "Service",
                    Label = "Notifications",
                    Properties = new Dictionary<string, string?> { ["Role"] = "Messaging" }
                }
            ]
        };

        var result = _service.Compare(left, right);

        Assert.Single(result.AddedNodes);
        Assert.Single(result.RemovedNodes);
        Assert.Empty(result.ModifiedNodes);
    }

    [Fact]
    public void Compare_ShouldTreatConnectedEdgeAsModified_WhenEndpointsAreSemanticallyMatched()
    {
        var left = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode { Id = "n1", Type = "Service", Label = "Auth", Properties = new Dictionary<string, string?> { ["Role"] = "Gateway" } },
                new DiagramNode { Id = "n2", Type = "Database", Label = "UsersDb", Properties = new Dictionary<string, string?> { ["Engine"] = "MongoDB" } }
            ],
            Edges =
            [
                new DiagramEdge
                {
                    SourceId = "n1",
                    TargetId = "n2",
                    Type = "Connection",
                    Label = "Reads"
                }
            ]
        };

        var right = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode { Id = "m1", Type = "Service", Label = "Authentication", Properties = new Dictionary<string, string?> { ["Role"] = "Gateway" } },
                new DiagramNode { Id = "m2", Type = "Database", Label = "UserStore", Properties = new Dictionary<string, string?> { ["Engine"] = "MongoDB" } }
            ],
            Edges =
            [
                new DiagramEdge
                {
                    SourceId = "m1",
                    TargetId = "m2",
                    Type = "Connection",
                    Label = "Reads data"
                }
            ]
        };

        var result = _service.Compare(left, right);

        Assert.Empty(result.AddedEdges);
        Assert.Empty(result.RemovedEdges);
        var modifiedEdge = Assert.Single(result.ModifiedEdges);
        var matchedEdge = Assert.Single(result.MatchedEdges);
        Assert.Contains("edge:semantic:", modifiedEdge.MatchKey);
        Assert.Equal(ModelMatchType.Semantic, modifiedEdge.MatchType);
        Assert.Equal(ModelMatchType.Semantic, matchedEdge.MatchType);
        Assert.True(modifiedEdge.Score >= 0.70d);
        Assert.Contains(modifiedEdge.Changes, change => change.PropertyName == "Label");
    }

    [Fact]
    public void Compare_ShouldKeepEdgesSeparated_WhenTopologyDoesNotMatch()
    {
        var left = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode { Id = "n1", Type = "Service", Label = "Auth" },
                new DiagramNode { Id = "n2", Type = "Database", Label = "UsersDb" }
            ],
            Edges =
            [
                new DiagramEdge
                {
                    SourceId = "n1",
                    TargetId = "n2",
                    Type = "Connection",
                    Label = "Reads"
                }
            ]
        };

        var right = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode { Id = "m1", Type = "Service", Label = "Auth" },
                new DiagramNode { Id = "m2", Type = "Database", Label = "UsersDb" },
                new DiagramNode { Id = "m3", Type = "Queue", Label = "AuditQueue" }
            ],
            Edges =
            [
                new DiagramEdge
                {
                    SourceId = "m1",
                    TargetId = "m3",
                    Type = "Connection",
                    Label = "Reads"
                }
            ]
        };

        var result = _service.Compare(left, right);

        Assert.Single(result.AddedEdges);
        Assert.Single(result.RemovedEdges);
        Assert.Empty(result.ModifiedEdges);
    }

    [Fact]
    public void Compare_ShouldExposeSemanticMatchesForTraceability()
    {
        var left = new NormalizedDiagram
        {
            Nodes =
            [
                new DiagramNode
                {
                    Type = "Service",
                    Label = "Auth",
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
                    Type = "Service",
                    Label = "Authentication",
                    Properties = new Dictionary<string, string?> { ["Role"] = "Gateway" }
                }
            ]
        };

        var result = _service.Compare(left, right);

        var matchedNode = Assert.Single(result.MatchedNodes);
        Assert.Equal(ModelMatchType.Semantic, matchedNode.MatchType);
        Assert.True(matchedNode.Score >= 0.65d);
        Assert.Equal("Auth", matchedNode.Left.Label);
        Assert.Equal("Authentication", matchedNode.Right.Label);
    }
}
