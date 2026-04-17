using DiagramComparer.Core.Models;
using ModelMatchType = DiagramComparer.Core.Models.MatchType;

namespace DiagramComparer.Core.Services;

public sealed class DiagramComparisonService : IDiagramComparisonService
{
    private const double SemanticNodeMatchThreshold = 0.65d;

    public DiagramComparisonResult Compare(NormalizedDiagram left, NormalizedDiagram right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var nodeMatches = MatchNodes(left, right);
        var edgeMatches = MatchEdges(left, right, nodeMatches);

        var addedNodes = right.Nodes
            .Except(nodeMatches.Select(match => match.Right))
            .OrderBy(node => node.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var removedNodes = left.Nodes
            .Except(nodeMatches.Select(match => match.Left))
            .OrderBy(node => node.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var modifiedNodes = nodeMatches
            .Select(match => new { match.MatchKey, match.MatchType, match.Score, match.Left, match.Right, Changes = GetNodeChanges(match.Left, match.Right) })
            .Where(entry => entry.Changes.Count > 0)
            .Select(entry => new ModifiedNode(entry.MatchKey, entry.MatchType, entry.Score, entry.Left, entry.Right, entry.Changes))
            .ToArray();

        var addedEdges = right.Edges
            .Except(edgeMatches.Select(match => match.Right))
            .OrderBy(edge => edge.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var removedEdges = left.Edges
            .Except(edgeMatches.Select(match => match.Left))
            .OrderBy(edge => edge.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var modifiedEdges = edgeMatches
            .Select(match => new { match.MatchKey, match.MatchType, match.Score, match.Left, match.Right, Changes = GetEdgeChanges(match.Left, match.Right) })
            .Where(entry => entry.Changes.Count > 0)
            .Select(entry => new ModifiedEdge(entry.MatchKey, entry.MatchType, entry.Score, entry.Left, entry.Right, entry.Changes))
            .ToArray();

        return new DiagramComparisonResult
        {
            MatchedNodes = nodeMatches
                .Select(match => new MatchedNode(match.MatchKey, match.MatchType, match.Score, match.Left, match.Right))
                .ToArray(),
            AddedNodes = addedNodes,
            RemovedNodes = removedNodes,
            ModifiedNodes = modifiedNodes,
            MatchedEdges = edgeMatches
                .Select(match => new MatchedEdge(match.MatchKey, match.MatchType, match.Score, match.Left, match.Right))
                .ToArray(),
            AddedEdges = addedEdges,
            RemovedEdges = removedEdges,
            ModifiedEdges = modifiedEdges,
            SimilarityScore = CalculateSimilarity(left, right, addedNodes.Length, removedNodes.Length, modifiedNodes.Length, addedEdges.Length, removedEdges.Length, modifiedEdges.Length)
        };
    }

    private static IReadOnlyCollection<NodeMatch> MatchNodes(NormalizedDiagram left, NormalizedDiagram right)
    {
        var matches = new List<NodeMatch>();

        var leftById = left.Nodes
            .Where(node => !string.IsNullOrWhiteSpace(node.Id))
            .GroupBy(node => node.Id.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        var rightById = right.Nodes
            .Where(node => !string.IsNullOrWhiteSpace(node.Id))
            .GroupBy(node => node.Id.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var nodeId in leftById.Keys.Intersect(rightById.Keys, StringComparer.OrdinalIgnoreCase))
        {
            matches.Add(new NodeMatch($"node:id:{nodeId}", ModelMatchType.ExactId, 1d, leftById[nodeId], rightById[nodeId]));
        }

        var matchedLeftNodes = matches.Select(match => match.Left).ToHashSet();
        var matchedRightNodes = matches.Select(match => match.Right).ToHashSet();

        var unmatchedLeftNodes = left.Nodes
            .Where(node => !matchedLeftNodes.Contains(node))
            .ToList();

        var unmatchedRightNodes = right.Nodes
            .Where(node => !matchedRightNodes.Contains(node))
            .ToList();

        foreach (var leftNode in unmatchedLeftNodes)
        {
            var candidate = unmatchedRightNodes
                .Select(rightNode => new
                {
                    Node = rightNode,
                    Score = CalculateSemanticNodeSimilarity(left, leftNode, right, rightNode)
                })
                .Where(entry => entry.Score >= SemanticNodeMatchThreshold)
                .OrderByDescending(entry => entry.Score)
                .ThenBy(entry => entry.Node.Label, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();

            if (candidate is null)
            {
                continue;
            }

            matches.Add(new NodeMatch(GetSemanticNodeMatchKey(leftNode, candidate.Node), ModelMatchType.Semantic, candidate.Score, leftNode, candidate.Node));
            unmatchedRightNodes.Remove(candidate.Node);
        }

        return matches;
    }

    private static IReadOnlyCollection<EdgeMatch> MatchEdges(
        NormalizedDiagram left,
        NormalizedDiagram right,
        IReadOnlyCollection<NodeMatch> nodeMatches)
    {
        var matches = new List<EdgeMatch>();

        var leftById = left.Edges
            .Where(edge => !string.IsNullOrWhiteSpace(edge.Id))
            .GroupBy(edge => edge.Id.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        var rightById = right.Edges
            .Where(edge => !string.IsNullOrWhiteSpace(edge.Id))
            .GroupBy(edge => edge.Id.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var edgeId in leftById.Keys.Intersect(rightById.Keys, StringComparer.OrdinalIgnoreCase))
        {
            matches.Add(new EdgeMatch($"edge:id:{edgeId}", ModelMatchType.ExactId, 1d, leftById[edgeId], rightById[edgeId]));
        }

        var matchedLeftEdges = matches.Select(match => match.Left).ToHashSet();
        var matchedRightEdges = matches.Select(match => match.Right).ToHashSet();

        var unmatchedLeftEdges = left.Edges
            .Where(edge => !matchedLeftEdges.Contains(edge))
            .ToList();

        var unmatchedRightEdges = right.Edges
            .Where(edge => !matchedRightEdges.Contains(edge))
            .ToList();

        var nodeIdMappings = BuildNodeIdMappings(nodeMatches);

        foreach (var leftEdge in unmatchedLeftEdges)
        {
            var candidate = unmatchedRightEdges
                .Select(rightEdge => new
                {
                    Edge = rightEdge,
                    Score = CalculateSemanticEdgeSimilarity(leftEdge, rightEdge, nodeIdMappings)
                })
                .Where(entry => entry.Score >= 0.70d)
                .OrderByDescending(entry => entry.Score)
                .ThenBy(entry => entry.Edge.Label, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();

            if (candidate is null)
            {
                continue;
            }

            matches.Add(new EdgeMatch(GetSemanticEdgeMatchKey(leftEdge, candidate.Edge), ModelMatchType.Semantic, candidate.Score, leftEdge, candidate.Edge));
            unmatchedRightEdges.Remove(candidate.Edge);
        }

        return matches;
    }

    private static string GetNodeMatchKey(DiagramNode node)
    {
        if (!string.IsNullOrWhiteSpace(node.Id))
        {
            return $"node:id:{node.Id.Trim()}";
        }

        return $"node:fallback:{node.Type.Trim()}|{node.Label?.Trim()}";
    }

    private static string GetEdgeMatchKey(DiagramEdge edge)
    {
        if (!string.IsNullOrWhiteSpace(edge.Id))
        {
            return $"edge:id:{edge.Id.Trim()}";
        }

        return $"edge:fallback:{edge.SourceId.Trim()}|{edge.TargetId.Trim()}|{edge.Type.Trim()}|{edge.Label?.Trim()}";
    }

    private static string GetSemanticNodeMatchKey(DiagramNode left, DiagramNode right)
    {
        var leftDescriptor = $"{left.Type.Trim()}|{left.Label?.Trim()}";
        var rightDescriptor = $"{right.Type.Trim()}|{right.Label?.Trim()}";
        return $"node:semantic:{leftDescriptor}->{rightDescriptor}";
    }

    private static string GetSemanticEdgeMatchKey(DiagramEdge left, DiagramEdge right)
    {
        var leftDescriptor = $"{left.SourceId.Trim()}|{left.TargetId.Trim()}|{left.Type.Trim()}|{left.Label?.Trim()}";
        var rightDescriptor = $"{right.SourceId.Trim()}|{right.TargetId.Trim()}|{right.Type.Trim()}|{right.Label?.Trim()}";
        return $"edge:semantic:{leftDescriptor}->{rightDescriptor}";
    }

    private static List<PropertyChange> GetNodeChanges(DiagramNode left, DiagramNode right)
    {
        var changes = new List<PropertyChange>();

        AddChangeIfNeeded(changes, "Type", left.Type, right.Type);
        AddChangeIfNeeded(changes, "Label", left.Label, right.Label);
        changes.AddRange(GetDictionaryChanges(left.Properties, right.Properties));

        return changes;
    }

    private static List<PropertyChange> GetEdgeChanges(DiagramEdge left, DiagramEdge right)
    {
        var changes = new List<PropertyChange>();

        AddChangeIfNeeded(changes, "SourceId", left.SourceId, right.SourceId);
        AddChangeIfNeeded(changes, "TargetId", left.TargetId, right.TargetId);
        AddChangeIfNeeded(changes, "Type", left.Type, right.Type);
        AddChangeIfNeeded(changes, "Label", left.Label, right.Label);
        changes.AddRange(GetDictionaryChanges(left.Properties, right.Properties));

        return changes;
    }

    private static IEnumerable<PropertyChange> GetDictionaryChanges(
        IReadOnlyDictionary<string, string?> left,
        IReadOnlyDictionary<string, string?> right)
    {
        var propertyNames = left.Keys
            .Concat(right.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(key => key, StringComparer.OrdinalIgnoreCase);

        foreach (var propertyName in propertyNames)
        {
            left.TryGetValue(propertyName, out var leftValue);
            right.TryGetValue(propertyName, out var rightValue);

            if (!string.Equals(leftValue, rightValue, StringComparison.Ordinal))
            {
                yield return new PropertyChange(propertyName, leftValue, rightValue);
            }
        }
    }

    private static void AddChangeIfNeeded(List<PropertyChange> changes, string propertyName, string? leftValue, string? rightValue)
    {
        if (!string.Equals(leftValue, rightValue, StringComparison.Ordinal))
        {
            changes.Add(new PropertyChange(propertyName, leftValue, rightValue));
        }
    }

    private static double CalculateSemanticNodeSimilarity(
        NormalizedDiagram leftDiagram,
        DiagramNode leftNode,
        NormalizedDiagram rightDiagram,
        DiagramNode rightNode)
    {
        if (!string.Equals(leftNode.Type, rightNode.Type, StringComparison.OrdinalIgnoreCase))
        {
            return 0d;
        }

        var labelSimilarity = CalculateLabelSimilarity(leftNode.Label, rightNode.Label);
        var propertySimilarity = CalculatePropertySimilarity(leftNode.Properties, rightNode.Properties);
        var degreeSimilarity = CalculateDegreeSimilarity(leftDiagram, leftNode, rightDiagram, rightNode);

        return Math.Round((labelSimilarity * 0.55d) + (propertySimilarity * 0.30d) + (degreeSimilarity * 0.15d), 4);
    }

    private static Dictionary<string, string> BuildNodeIdMappings(IReadOnlyCollection<NodeMatch> nodeMatches)
    {
        var mappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var match in nodeMatches)
        {
            if (!string.IsNullOrWhiteSpace(match.Left.Id) && !string.IsNullOrWhiteSpace(match.Right.Id))
            {
                mappings[match.Left.Id.Trim()] = match.Right.Id.Trim();
            }
        }

        return mappings;
    }

    private static double CalculateSemanticEdgeSimilarity(
        DiagramEdge leftEdge,
        DiagramEdge rightEdge,
        IReadOnlyDictionary<string, string> nodeIdMappings)
    {
        if (!string.Equals(leftEdge.Type, rightEdge.Type, StringComparison.OrdinalIgnoreCase))
        {
            return 0d;
        }

        var topologySimilarity = CalculateTopologySimilarity(leftEdge, rightEdge, nodeIdMappings);
        if (topologySimilarity <= 0d)
        {
            return 0d;
        }

        var labelSimilarity = CalculateLabelSimilarity(leftEdge.Label, rightEdge.Label);
        var propertySimilarity = CalculatePropertySimilarity(leftEdge.Properties, rightEdge.Properties);

        return Math.Round((topologySimilarity * 0.60d) + (labelSimilarity * 0.20d) + (propertySimilarity * 0.20d), 4);
    }

    private static double CalculateTopologySimilarity(
        DiagramEdge leftEdge,
        DiagramEdge rightEdge,
        IReadOnlyDictionary<string, string> nodeIdMappings)
    {
        var expectedSourceId = ResolveMappedNodeId(leftEdge.SourceId, nodeIdMappings);
        var expectedTargetId = ResolveMappedNodeId(leftEdge.TargetId, nodeIdMappings);

        var directMatch =
            string.Equals(expectedSourceId, rightEdge.SourceId, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(expectedTargetId, rightEdge.TargetId, StringComparison.OrdinalIgnoreCase);

        if (directMatch)
        {
            return 1d;
        }

        var partialMatches = 0;

        if (!string.IsNullOrWhiteSpace(expectedSourceId) &&
            string.Equals(expectedSourceId, rightEdge.SourceId, StringComparison.OrdinalIgnoreCase))
        {
            partialMatches++;
        }

        if (!string.IsNullOrWhiteSpace(expectedTargetId) &&
            string.Equals(expectedTargetId, rightEdge.TargetId, StringComparison.OrdinalIgnoreCase))
        {
            partialMatches++;
        }

        return partialMatches / 2d;
    }

    private static string ResolveMappedNodeId(string nodeId, IReadOnlyDictionary<string, string> nodeIdMappings)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            return string.Empty;
        }

        return nodeIdMappings.TryGetValue(nodeId.Trim(), out var mappedId)
            ? mappedId
            : nodeId.Trim();
    }

    private static double CalculateLabelSimilarity(string? leftLabel, string? rightLabel)
    {
        var normalizedLeft = NormalizeText(leftLabel);
        var normalizedRight = NormalizeText(rightLabel);

        if (string.IsNullOrWhiteSpace(normalizedLeft) && string.IsNullOrWhiteSpace(normalizedRight))
        {
            return 0.5d;
        }

        if (string.IsNullOrWhiteSpace(normalizedLeft) || string.IsNullOrWhiteSpace(normalizedRight))
        {
            return 0d;
        }

        if (string.Equals(normalizedLeft, normalizedRight, StringComparison.Ordinal))
        {
            return 1d;
        }

        if (normalizedLeft.Contains(normalizedRight, StringComparison.Ordinal) ||
            normalizedRight.Contains(normalizedLeft, StringComparison.Ordinal))
        {
            return 0.85d;
        }

        var distance = CalculateLevenshteinDistance(normalizedLeft, normalizedRight);
        var maxLength = Math.Max(normalizedLeft.Length, normalizedRight.Length);
        return maxLength == 0 ? 1d : 1d - (distance / (double)maxLength);
    }

    private static double CalculatePropertySimilarity(
        IReadOnlyDictionary<string, string?> leftProperties,
        IReadOnlyDictionary<string, string?> rightProperties)
    {
        var propertyNames = leftProperties.Keys
            .Concat(rightProperties.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (propertyNames.Length == 0)
        {
            return 0.5d;
        }

        var matchingProperties = propertyNames.Count(propertyName =>
        {
            leftProperties.TryGetValue(propertyName, out var leftValue);
            rightProperties.TryGetValue(propertyName, out var rightValue);
            return string.Equals(leftValue, rightValue, StringComparison.Ordinal);
        });

        return matchingProperties / (double)propertyNames.Length;
    }

    private static double CalculateDegreeSimilarity(
        NormalizedDiagram leftDiagram,
        DiagramNode leftNode,
        NormalizedDiagram rightDiagram,
        DiagramNode rightNode)
    {
        if (string.IsNullOrWhiteSpace(leftNode.Id) || string.IsNullOrWhiteSpace(rightNode.Id))
        {
            return 0.5d;
        }

        var leftDegree = leftDiagram.Edges.Count(edge =>
            string.Equals(edge.SourceId, leftNode.Id, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(edge.TargetId, leftNode.Id, StringComparison.OrdinalIgnoreCase));

        var rightDegree = rightDiagram.Edges.Count(edge =>
            string.Equals(edge.SourceId, rightNode.Id, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(edge.TargetId, rightNode.Id, StringComparison.OrdinalIgnoreCase));

        if (leftDegree == 0 && rightDegree == 0)
        {
            return 1d;
        }

        var maxDegree = Math.Max(leftDegree, rightDegree);
        var distance = Math.Abs(leftDegree - rightDegree);
        return 1d - (distance / (double)maxDegree);
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return new string(value
            .Trim()
            .ToLowerInvariant()
            .Where(character => !char.IsWhiteSpace(character))
            .ToArray());
    }

    private static int CalculateLevenshteinDistance(string left, string right)
    {
        var distances = new int[left.Length + 1, right.Length + 1];

        for (var leftIndex = 0; leftIndex <= left.Length; leftIndex++)
        {
            distances[leftIndex, 0] = leftIndex;
        }

        for (var rightIndex = 0; rightIndex <= right.Length; rightIndex++)
        {
            distances[0, rightIndex] = rightIndex;
        }

        for (var leftIndex = 1; leftIndex <= left.Length; leftIndex++)
        {
            for (var rightIndex = 1; rightIndex <= right.Length; rightIndex++)
            {
                var substitutionCost = left[leftIndex - 1] == right[rightIndex - 1] ? 0 : 1;

                distances[leftIndex, rightIndex] = Math.Min(
                    Math.Min(
                        distances[leftIndex - 1, rightIndex] + 1,
                        distances[leftIndex, rightIndex - 1] + 1),
                    distances[leftIndex - 1, rightIndex - 1] + substitutionCost);
            }
        }

        return distances[left.Length, right.Length];
    }

    private static double CalculateSimilarity(
        NormalizedDiagram left,
        NormalizedDiagram right,
        int addedNodes,
        int removedNodes,
        int modifiedNodes,
        int addedEdges,
        int removedEdges,
        int modifiedEdges)
    {
        var totalElements = left.Nodes.Count + right.Nodes.Count + left.Edges.Count + right.Edges.Count;
        if (totalElements == 0)
        {
            return 1d;
        }

        var penalty = addedNodes + removedNodes + modifiedNodes + addedEdges + removedEdges + modifiedEdges;
        var similarity = 1d - (penalty / (double)totalElements);

        return Math.Round(Math.Clamp(similarity, 0d, 1d), 4);
    }

    private sealed record NodeMatch(string MatchKey, ModelMatchType MatchType, double Score, DiagramNode Left, DiagramNode Right);

    private sealed record EdgeMatch(string MatchKey, ModelMatchType MatchType, double Score, DiagramEdge Left, DiagramEdge Right);
}
