using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Services;

public sealed class DiagramComparisonService : IDiagramComparisonService
{
    public DiagramComparisonResult Compare(NormalizedDiagram left, NormalizedDiagram right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var leftNodes = left.Nodes.ToDictionary(GetNodeMatchKey, StringComparer.OrdinalIgnoreCase);
        var rightNodes = right.Nodes.ToDictionary(GetNodeMatchKey, StringComparer.OrdinalIgnoreCase);
        var leftEdges = left.Edges.ToDictionary(GetEdgeMatchKey, StringComparer.OrdinalIgnoreCase);
        var rightEdges = right.Edges.ToDictionary(GetEdgeMatchKey, StringComparer.OrdinalIgnoreCase);

        var addedNodes = rightNodes
            .Where(entry => !leftNodes.ContainsKey(entry.Key))
            .Select(entry => entry.Value)
            .OrderBy(node => node.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var removedNodes = leftNodes
            .Where(entry => !rightNodes.ContainsKey(entry.Key))
            .Select(entry => entry.Value)
            .OrderBy(node => node.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var modifiedNodes = leftNodes.Keys
            .Intersect(rightNodes.Keys, StringComparer.OrdinalIgnoreCase)
            .Select(key => new { Key = key, Changes = GetNodeChanges(leftNodes[key], rightNodes[key]) })
            .Where(entry => entry.Changes.Count > 0)
            .Select(entry => new ModifiedNode(entry.Key, leftNodes[entry.Key], rightNodes[entry.Key], entry.Changes))
            .ToArray();

        var addedEdges = rightEdges
            .Where(entry => !leftEdges.ContainsKey(entry.Key))
            .Select(entry => entry.Value)
            .OrderBy(edge => edge.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var removedEdges = leftEdges
            .Where(entry => !rightEdges.ContainsKey(entry.Key))
            .Select(entry => entry.Value)
            .OrderBy(edge => edge.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var modifiedEdges = leftEdges.Keys
            .Intersect(rightEdges.Keys, StringComparer.OrdinalIgnoreCase)
            .Select(key => new { Key = key, Changes = GetEdgeChanges(leftEdges[key], rightEdges[key]) })
            .Where(entry => entry.Changes.Count > 0)
            .Select(entry => new ModifiedEdge(entry.Key, leftEdges[entry.Key], rightEdges[entry.Key], entry.Changes))
            .ToArray();

        return new DiagramComparisonResult
        {
            AddedNodes = addedNodes,
            RemovedNodes = removedNodes,
            ModifiedNodes = modifiedNodes,
            AddedEdges = addedEdges,
            RemovedEdges = removedEdges,
            ModifiedEdges = modifiedEdges,
            SimilarityScore = CalculateSimilarity(left, right, addedNodes.Length, removedNodes.Length, modifiedNodes.Length, addedEdges.Length, removedEdges.Length, modifiedEdges.Length)
        };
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
}
