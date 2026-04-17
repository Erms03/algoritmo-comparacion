using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Services;

public sealed class MergeAnalysisService(IDiagramComparisonService comparisonService) : IMergeAnalysisService
{
    public DiagramMergeAnalysisResult Analyze(NormalizedDiagram @base, NormalizedDiagram left, NormalizedDiagram right)
    {
        ArgumentNullException.ThrowIfNull(@base);
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var baseLeftComparison = comparisonService.Compare(@base, left);
        var baseRightComparison = comparisonService.Compare(@base, right);

        var mergedNodes = new List<DiagramNode>();
        var mergedEdges = new List<DiagramEdge>();
        var nodeConflicts = new List<NodeMergeConflict>();
        var edgeConflicts = new List<EdgeMergeConflict>();

        AnalyzeNodes(@base, left, right, baseLeftComparison, baseRightComparison, mergedNodes, nodeConflicts);
        AnalyzeEdges(@base, left, right, baseLeftComparison, baseRightComparison, mergedEdges, edgeConflicts);

        return new DiagramMergeAnalysisResult
        {
            MergedDiagram = new NormalizedDiagram
            {
                DiagramId = right.DiagramId ?? left.DiagramId ?? @base.DiagramId,
                DiagramType = right.DiagramType ?? left.DiagramType ?? @base.DiagramType,
                Nodes = mergedNodes.OrderBy(node => node.Id, StringComparer.OrdinalIgnoreCase).ToList(),
                Edges = mergedEdges.OrderBy(edge => edge.Id, StringComparer.OrdinalIgnoreCase).ToList()
            },
            NodeConflicts = nodeConflicts,
            EdgeConflicts = edgeConflicts
        };
    }

    private static void AnalyzeNodes(
        NormalizedDiagram @base,
        NormalizedDiagram left,
        NormalizedDiagram right,
        DiagramComparisonResult baseLeftComparison,
        DiagramComparisonResult baseRightComparison,
        ICollection<DiagramNode> mergedNodes,
        ICollection<NodeMergeConflict> conflicts)
    {
        var baseNodes = @base.Nodes.ToDictionary(GetNodeKey, StringComparer.OrdinalIgnoreCase);
        var leftNodes = AlignNodes(@base, left, baseLeftComparison, "left");
        var rightNodes = AlignNodes(@base, right, baseRightComparison, "right");

        foreach (var key in baseNodes.Keys.Concat(leftNodes.Keys).Concat(rightNodes.Keys).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            baseNodes.TryGetValue(key, out var baseNode);
            leftNodes.TryGetValue(key, out var leftNode);
            rightNodes.TryGetValue(key, out var rightNode);

            var resolution = ResolveNode(baseNode, leftNode, rightNode, key);
            if (resolution.MergedNode is not null)
            {
                mergedNodes.Add(resolution.MergedNode);
            }

            if (resolution.Conflict is not null)
            {
                conflicts.Add(resolution.Conflict);
            }
        }
    }

    private static void AnalyzeEdges(
        NormalizedDiagram @base,
        NormalizedDiagram left,
        NormalizedDiagram right,
        DiagramComparisonResult baseLeftComparison,
        DiagramComparisonResult baseRightComparison,
        ICollection<DiagramEdge> mergedEdges,
        ICollection<EdgeMergeConflict> conflicts)
    {
        var baseEdges = @base.Edges.ToDictionary(GetEdgeKey, StringComparer.OrdinalIgnoreCase);
        var leftEdges = AlignEdges(@base, left, baseLeftComparison, "left");
        var rightEdges = AlignEdges(@base, right, baseRightComparison, "right");

        foreach (var key in baseEdges.Keys.Concat(leftEdges.Keys).Concat(rightEdges.Keys).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            baseEdges.TryGetValue(key, out var baseEdge);
            leftEdges.TryGetValue(key, out var leftEdge);
            rightEdges.TryGetValue(key, out var rightEdge);

            var resolution = ResolveEdge(baseEdge, leftEdge, rightEdge, key);
            if (resolution.MergedEdge is not null)
            {
                mergedEdges.Add(resolution.MergedEdge);
            }

            if (resolution.Conflict is not null)
            {
                conflicts.Add(resolution.Conflict);
            }
        }
    }

    private static Dictionary<string, DiagramNode> AlignNodes(
        NormalizedDiagram @base,
        NormalizedDiagram branch,
        DiagramComparisonResult comparison,
        string branchName)
    {
        var alignedNodes = new Dictionary<string, DiagramNode>(StringComparer.OrdinalIgnoreCase);

        foreach (var match in comparison.MatchedNodes)
        {
            alignedNodes[GetNodeKey(match.Left)] = match.Right;
        }

        foreach (var branchNode in branch.Nodes.Where(node => comparison.AddedNodes.Contains(node)))
        {
            alignedNodes[$"{branchName}:add:{GetNodeKey(branchNode)}"] = branchNode;
        }

        return alignedNodes;
    }

    private static Dictionary<string, DiagramEdge> AlignEdges(
        NormalizedDiagram @base,
        NormalizedDiagram branch,
        DiagramComparisonResult comparison,
        string branchName)
    {
        var alignedEdges = new Dictionary<string, DiagramEdge>(StringComparer.OrdinalIgnoreCase);

        foreach (var match in comparison.MatchedEdges)
        {
            alignedEdges[GetEdgeKey(match.Left)] = match.Right;
        }

        foreach (var branchEdge in branch.Edges.Where(edge => comparison.AddedEdges.Contains(edge)))
        {
            alignedEdges[$"{branchName}:add:{GetEdgeKey(branchEdge)}"] = branchEdge;
        }

        return alignedEdges;
    }

    private static NodeResolution ResolveNode(DiagramNode? baseNode, DiagramNode? leftNode, DiagramNode? rightNode, string key)
    {
        if (NodeEquals(leftNode, rightNode))
        {
            return new NodeResolution(leftNode, null);
        }

        if (NodeEquals(baseNode, leftNode) && !NodeEquals(baseNode, rightNode))
        {
            return new NodeResolution(rightNode, null);
        }

        if (NodeEquals(baseNode, rightNode) && !NodeEquals(baseNode, leftNode))
        {
            return new NodeResolution(leftNode, null);
        }

        if (baseNode is null)
        {
            if (leftNode is null)
            {
                return new NodeResolution(rightNode, null);
            }

            if (rightNode is null)
            {
                return new NodeResolution(leftNode, null);
            }

            return new NodeResolution(null, BuildNodeConflict(key, "Concurrent node creation with different content.", baseNode, leftNode, rightNode, MergeResolutionStrategy.KeepLeft));
        }

        if (leftNode is null && rightNode is null)
        {
            return new NodeResolution(null, null);
        }

        if (leftNode is null || rightNode is null)
        {
            var recommended = leftNode is null ? MergeResolutionStrategy.KeepRight : MergeResolutionStrategy.KeepLeft;
            return new NodeResolution(null, BuildNodeConflict(key, "Node deleted in one branch and modified in the other.", baseNode, leftNode, rightNode, recommended));
        }

        if (TryMergeNodeChanges(baseNode, leftNode, rightNode, out var mergedNode))
        {
            return new NodeResolution(mergedNode, null);
        }

        return new NodeResolution(null, BuildNodeConflict(key, "Node modified differently in both branches.", baseNode, leftNode, rightNode, MergeResolutionStrategy.KeepLeft));
    }

    private static EdgeResolution ResolveEdge(DiagramEdge? baseEdge, DiagramEdge? leftEdge, DiagramEdge? rightEdge, string key)
    {
        if (EdgeEquals(leftEdge, rightEdge))
        {
            return new EdgeResolution(leftEdge, null);
        }

        if (EdgeEquals(baseEdge, leftEdge) && !EdgeEquals(baseEdge, rightEdge))
        {
            return new EdgeResolution(rightEdge, null);
        }

        if (EdgeEquals(baseEdge, rightEdge) && !EdgeEquals(baseEdge, leftEdge))
        {
            return new EdgeResolution(leftEdge, null);
        }

        if (baseEdge is null)
        {
            if (leftEdge is null)
            {
                return new EdgeResolution(rightEdge, null);
            }

            if (rightEdge is null)
            {
                return new EdgeResolution(leftEdge, null);
            }

            return new EdgeResolution(null, BuildEdgeConflict(key, "Concurrent edge creation with different content.", baseEdge, leftEdge, rightEdge, MergeResolutionStrategy.KeepLeft));
        }

        if (leftEdge is null && rightEdge is null)
        {
            return new EdgeResolution(null, null);
        }

        if (leftEdge is null || rightEdge is null)
        {
            var recommended = leftEdge is null ? MergeResolutionStrategy.KeepRight : MergeResolutionStrategy.KeepLeft;
            return new EdgeResolution(null, BuildEdgeConflict(key, "Edge deleted in one branch and modified in the other.", baseEdge, leftEdge, rightEdge, recommended));
        }

        if (TryMergeEdgeChanges(baseEdge, leftEdge, rightEdge, out var mergedEdge))
        {
            return new EdgeResolution(mergedEdge, null);
        }

        return new EdgeResolution(null, BuildEdgeConflict(key, "Edge modified differently in both branches.", baseEdge, leftEdge, rightEdge, MergeResolutionStrategy.KeepLeft));
    }

    private static NodeMergeConflict BuildNodeConflict(
        string key,
        string reason,
        DiagramNode? baseNode,
        DiagramNode? leftNode,
        DiagramNode? rightNode,
        MergeResolutionStrategy recommended) =>
        new(
            key,
            reason,
            baseNode,
            leftNode,
            rightNode,
            DescribeNodeDifferences(leftNode, rightNode),
            BuildNodeOptions(baseNode, leftNode, rightNode, recommended));

    private static EdgeMergeConflict BuildEdgeConflict(
        string key,
        string reason,
        DiagramEdge? baseEdge,
        DiagramEdge? leftEdge,
        DiagramEdge? rightEdge,
        MergeResolutionStrategy recommended) =>
        new(
            key,
            reason,
            baseEdge,
            leftEdge,
            rightEdge,
            DescribeEdgeDifferences(leftEdge, rightEdge),
            BuildEdgeOptions(baseEdge, leftEdge, rightEdge, recommended));

    private static IReadOnlyCollection<ConflictResolutionOption> BuildNodeOptions(
        DiagramNode? baseNode,
        DiagramNode? leftNode,
        DiagramNode? rightNode,
        MergeResolutionStrategy recommended)
    {
        var options = new List<ConflictResolutionOption>();

        if (baseNode is not null)
        {
            options.Add(new ConflictResolutionOption(MergeResolutionStrategy.KeepBase, "Use the base version of the node.", recommended == MergeResolutionStrategy.KeepBase));
        }

        if (leftNode is not null)
        {
            options.Add(new ConflictResolutionOption(MergeResolutionStrategy.KeepLeft, "Use the left branch version of the node.", recommended == MergeResolutionStrategy.KeepLeft));
        }

        if (rightNode is not null)
        {
            options.Add(new ConflictResolutionOption(MergeResolutionStrategy.KeepRight, "Use the right branch version of the node.", recommended == MergeResolutionStrategy.KeepRight));
        }

        options.Add(new ConflictResolutionOption(MergeResolutionStrategy.Delete, "Remove the node from the merged diagram.", recommended == MergeResolutionStrategy.Delete));

        return options;
    }

    private static IReadOnlyCollection<ConflictResolutionOption> BuildEdgeOptions(
        DiagramEdge? baseEdge,
        DiagramEdge? leftEdge,
        DiagramEdge? rightEdge,
        MergeResolutionStrategy recommended)
    {
        var options = new List<ConflictResolutionOption>();

        if (baseEdge is not null)
        {
            options.Add(new ConflictResolutionOption(MergeResolutionStrategy.KeepBase, "Use the base version of the edge.", recommended == MergeResolutionStrategy.KeepBase));
        }

        if (leftEdge is not null)
        {
            options.Add(new ConflictResolutionOption(MergeResolutionStrategy.KeepLeft, "Use the left branch version of the edge.", recommended == MergeResolutionStrategy.KeepLeft));
        }

        if (rightEdge is not null)
        {
            options.Add(new ConflictResolutionOption(MergeResolutionStrategy.KeepRight, "Use the right branch version of the edge.", recommended == MergeResolutionStrategy.KeepRight));
        }

        options.Add(new ConflictResolutionOption(MergeResolutionStrategy.Delete, "Remove the edge from the merged diagram.", recommended == MergeResolutionStrategy.Delete));

        return options;
    }

    private static string GetNodeKey(DiagramNode node)
    {
        if (!string.IsNullOrWhiteSpace(node.Id))
        {
            return $"node:id:{node.Id.Trim()}";
        }

        return $"node:fallback:{node.Type.Trim()}|{node.Label?.Trim()}";
    }

    private static string GetEdgeKey(DiagramEdge edge)
    {
        if (!string.IsNullOrWhiteSpace(edge.Id))
        {
            return $"edge:id:{edge.Id.Trim()}";
        }

        return $"edge:fallback:{edge.SourceId.Trim()}|{edge.TargetId.Trim()}|{edge.Type.Trim()}|{edge.Label?.Trim()}";
    }

    private static bool NodeEquals(DiagramNode? left, DiagramNode? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        return string.Equals(left.Id, right.Id, StringComparison.Ordinal) &&
               string.Equals(left.Type, right.Type, StringComparison.Ordinal) &&
               string.Equals(left.Label, right.Label, StringComparison.Ordinal) &&
               DictionaryEquals(left.Properties, right.Properties);
    }

    private static bool EdgeEquals(DiagramEdge? left, DiagramEdge? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        return string.Equals(left.Id, right.Id, StringComparison.Ordinal) &&
               string.Equals(left.SourceId, right.SourceId, StringComparison.Ordinal) &&
               string.Equals(left.TargetId, right.TargetId, StringComparison.Ordinal) &&
               string.Equals(left.Type, right.Type, StringComparison.Ordinal) &&
               string.Equals(left.Label, right.Label, StringComparison.Ordinal) &&
               DictionaryEquals(left.Properties, right.Properties);
    }

    private static bool DictionaryEquals(IReadOnlyDictionary<string, string?> left, IReadOnlyDictionary<string, string?> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        foreach (var key in left.Keys)
        {
            if (!right.TryGetValue(key, out var rightValue))
            {
                return false;
            }

            if (!string.Equals(left[key], rightValue, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static IReadOnlyCollection<PropertyChange> DescribeNodeDifferences(DiagramNode? leftNode, DiagramNode? rightNode)
    {
        var differences = new List<PropertyChange>();

        AddDifference(differences, "id", leftNode?.Id, rightNode?.Id);
        AddDifference(differences, "type", leftNode?.Type, rightNode?.Type);
        AddDifference(differences, "label", leftNode?.Label, rightNode?.Label);
        AddDictionaryDifferences(differences, leftNode?.Properties, rightNode?.Properties);

        return differences;
    }

    private static IReadOnlyCollection<PropertyChange> DescribeEdgeDifferences(DiagramEdge? leftEdge, DiagramEdge? rightEdge)
    {
        var differences = new List<PropertyChange>();

        AddDifference(differences, "id", leftEdge?.Id, rightEdge?.Id);
        AddDifference(differences, "sourceId", leftEdge?.SourceId, rightEdge?.SourceId);
        AddDifference(differences, "targetId", leftEdge?.TargetId, rightEdge?.TargetId);
        AddDifference(differences, "type", leftEdge?.Type, rightEdge?.Type);
        AddDifference(differences, "label", leftEdge?.Label, rightEdge?.Label);
        AddDictionaryDifferences(differences, leftEdge?.Properties, rightEdge?.Properties);

        return differences;
    }

    private static void AddDictionaryDifferences(
        ICollection<PropertyChange> differences,
        IReadOnlyDictionary<string, string?>? leftProperties,
        IReadOnlyDictionary<string, string?>? rightProperties)
    {
        var left = leftProperties ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var right = rightProperties ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var keys = left.Keys.Concat(right.Keys).Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var key in keys)
        {
            left.TryGetValue(key, out var leftValue);
            right.TryGetValue(key, out var rightValue);
            AddDifference(differences, $"properties.{key}", leftValue, rightValue);
        }
    }

    private static void AddDifference(
        ICollection<PropertyChange> differences,
        string propertyName,
        string? leftValue,
        string? rightValue)
    {
        if (string.Equals(leftValue, rightValue, StringComparison.Ordinal))
        {
            return;
        }

        differences.Add(new PropertyChange(propertyName, leftValue, rightValue));
    }

    private static bool TryMergeNodeChanges(
        DiagramNode baseNode,
        DiagramNode leftNode,
        DiagramNode rightNode,
        out DiagramNode mergedNode)
    {
        mergedNode = default!;

        if (!TryMergeScalar(baseNode.Id, leftNode.Id, rightNode.Id, out var id) ||
            !TryMergeScalar(baseNode.Type, leftNode.Type, rightNode.Type, out var type) ||
            !TryMergeScalar(baseNode.Label, leftNode.Label, rightNode.Label, out var label) ||
            !TryMergeProperties(baseNode.Properties, leftNode.Properties, rightNode.Properties, out var properties))
        {
            return false;
        }

        mergedNode = new DiagramNode
        {
            Id = id,
            Type = type,
            Label = label,
            Properties = properties
        };

        return true;
    }

    private static bool TryMergeEdgeChanges(
        DiagramEdge baseEdge,
        DiagramEdge leftEdge,
        DiagramEdge rightEdge,
        out DiagramEdge mergedEdge)
    {
        mergedEdge = default!;

        if (!TryMergeScalar(baseEdge.Id, leftEdge.Id, rightEdge.Id, out var id) ||
            !TryMergeScalar(baseEdge.SourceId, leftEdge.SourceId, rightEdge.SourceId, out var sourceId) ||
            !TryMergeScalar(baseEdge.TargetId, leftEdge.TargetId, rightEdge.TargetId, out var targetId) ||
            !TryMergeScalar(baseEdge.Type, leftEdge.Type, rightEdge.Type, out var type) ||
            !TryMergeScalar(baseEdge.Label, leftEdge.Label, rightEdge.Label, out var label) ||
            !TryMergeProperties(baseEdge.Properties, leftEdge.Properties, rightEdge.Properties, out var properties))
        {
            return false;
        }

        mergedEdge = new DiagramEdge
        {
            Id = id,
            SourceId = sourceId,
            TargetId = targetId,
            Type = type,
            Label = label,
            Properties = properties
        };

        return true;
    }

    private static bool TryMergeProperties(
        IReadOnlyDictionary<string, string?> baseProperties,
        IReadOnlyDictionary<string, string?> leftProperties,
        IReadOnlyDictionary<string, string?> rightProperties,
        out Dictionary<string, string?> mergedProperties)
    {
        mergedProperties = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var allKeys = baseProperties.Keys
            .Concat(leftProperties.Keys)
            .Concat(rightProperties.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var key in allKeys)
        {
            baseProperties.TryGetValue(key, out var baseValue);
            leftProperties.TryGetValue(key, out var leftValue);
            rightProperties.TryGetValue(key, out var rightValue);

            if (!TryMergeScalar(baseValue, leftValue, rightValue, out var mergedValue))
            {
                mergedProperties = default!;
                return false;
            }

            if (mergedValue is not null)
            {
                mergedProperties[key] = mergedValue;
            }
        }

        return true;
    }

    private static bool TryMergeScalar<T>(T baseValue, T leftValue, T rightValue, out T mergedValue)
    {
        if (Equals(leftValue, rightValue))
        {
            mergedValue = leftValue;
            return true;
        }

        if (Equals(baseValue, leftValue))
        {
            mergedValue = rightValue;
            return true;
        }

        if (Equals(baseValue, rightValue))
        {
            mergedValue = leftValue;
            return true;
        }

        mergedValue = default!;
        return false;
    }

    private sealed record NodeResolution(DiagramNode? MergedNode, NodeMergeConflict? Conflict);

    private sealed record EdgeResolution(DiagramEdge? MergedEdge, EdgeMergeConflict? Conflict);
}
