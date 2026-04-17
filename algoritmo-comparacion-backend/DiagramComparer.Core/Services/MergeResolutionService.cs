using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Services;

public sealed class MergeResolutionService(IMergeAnalysisService mergeAnalysisService) : IMergeResolutionService
{
    public DiagramMergeResolutionResult Resolve(
        NormalizedDiagram @base,
        NormalizedDiagram left,
        NormalizedDiagram right,
        IReadOnlyCollection<ConflictResolutionChoice> nodeChoices,
        IReadOnlyCollection<ConflictResolutionChoice> edgeChoices)
    {
        ArgumentNullException.ThrowIfNull(@base);
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var analysis = mergeAnalysisService.Analyze(@base, left, right);
        return Resolve(analysis, nodeChoices, edgeChoices);
    }

    public DiagramMergeResolutionResult ResolveUsingRecommendations(
        NormalizedDiagram @base,
        NormalizedDiagram left,
        NormalizedDiagram right)
    {
        ArgumentNullException.ThrowIfNull(@base);
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var analysis = mergeAnalysisService.Analyze(@base, left, right);
        var nodeChoices = BuildRecommendedChoices(analysis.NodeConflicts);
        var edgeChoices = BuildRecommendedChoices(analysis.EdgeConflicts);

        return Resolve(analysis, nodeChoices, edgeChoices);
    }

    private static DiagramMergeResolutionResult Resolve(
        DiagramMergeAnalysisResult analysis,
        IReadOnlyCollection<ConflictResolutionChoice> nodeChoices,
        IReadOnlyCollection<ConflictResolutionChoice> edgeChoices)
    {
        ArgumentNullException.ThrowIfNull(analysis);

        var resolvedNodes = analysis.MergedDiagram.Nodes.ToList();
        var resolvedEdges = analysis.MergedDiagram.Edges.ToList();
        var appliedNodeResolutions = new List<AppliedConflictResolution>();
        var appliedEdgeResolutions = new List<AppliedConflictResolution>();
        var remainingNodeConflicts = new List<NodeMergeConflict>();
        var remainingEdgeConflicts = new List<EdgeMergeConflict>();

        foreach (var conflict in analysis.NodeConflicts)
        {
            var conflictChoices = nodeChoices
                .Where(choice => string.Equals(choice.ElementKey, conflict.ElementKey, StringComparison.OrdinalIgnoreCase))
                .ToArray();

            var elementChoice = conflictChoices.FirstOrDefault(choice => string.IsNullOrWhiteSpace(choice.PropertyName));

            if (elementChoice is not null)
            {
                var resolvedNode = ApplyNodeChoice(conflict, elementChoice.Strategy);
                if (resolvedNode is not null)
                {
                    resolvedNodes.Add(resolvedNode);
                }

                appliedNodeResolutions.Add(new AppliedConflictResolution(conflict.ElementKey, elementChoice.Strategy));
                continue;
            }

            if (TryApplyNodePropertyChoices(conflict, conflictChoices, out var propertyResolvedNode, out var nodePropertyResolutions))
            {
                if (propertyResolvedNode is not null)
                {
                    resolvedNodes.Add(propertyResolvedNode);
                }

                appliedNodeResolutions.AddRange(nodePropertyResolutions);
                continue;
            }

            remainingNodeConflicts.Add(conflict);
        }

        foreach (var conflict in analysis.EdgeConflicts)
        {
            var conflictChoices = edgeChoices
                .Where(choice => string.Equals(choice.ElementKey, conflict.ElementKey, StringComparison.OrdinalIgnoreCase))
                .ToArray();

            var elementChoice = conflictChoices.FirstOrDefault(choice => string.IsNullOrWhiteSpace(choice.PropertyName));

            if (elementChoice is not null)
            {
                var resolvedEdge = ApplyEdgeChoice(conflict, elementChoice.Strategy);
                if (resolvedEdge is not null)
                {
                    resolvedEdges.Add(resolvedEdge);
                }

                appliedEdgeResolutions.Add(new AppliedConflictResolution(conflict.ElementKey, elementChoice.Strategy));
                continue;
            }

            if (TryApplyEdgePropertyChoices(conflict, conflictChoices, out var propertyResolvedEdge, out var edgePropertyResolutions))
            {
                if (propertyResolvedEdge is not null)
                {
                    resolvedEdges.Add(propertyResolvedEdge);
                }

                appliedEdgeResolutions.AddRange(edgePropertyResolutions);
                continue;
            }

            remainingEdgeConflicts.Add(conflict);
        }

        return new DiagramMergeResolutionResult
        {
            ResolvedDiagram = new NormalizedDiagram
            {
                DiagramId = analysis.MergedDiagram.DiagramId,
                DiagramType = analysis.MergedDiagram.DiagramType,
                Nodes = resolvedNodes.OrderBy(node => node.Id, StringComparer.OrdinalIgnoreCase).ToList(),
                Edges = resolvedEdges.OrderBy(edge => edge.Id, StringComparer.OrdinalIgnoreCase).ToList()
            },
            AppliedNodeResolutions = appliedNodeResolutions,
            AppliedEdgeResolutions = appliedEdgeResolutions,
            RemainingNodeConflicts = remainingNodeConflicts,
            RemainingEdgeConflicts = remainingEdgeConflicts
        };
    }

    private static IReadOnlyCollection<ConflictResolutionChoice> BuildRecommendedChoices(
        IEnumerable<NodeMergeConflict> conflicts) =>
        conflicts
            .SelectMany(conflict => conflict.Options
                .Where(option => option.IsRecommended)
                .Take(1)
                .Select(option => new ConflictResolutionChoice(conflict.ElementKey, option.Strategy)))
            .ToArray();

    private static IReadOnlyCollection<ConflictResolutionChoice> BuildRecommendedChoices(
        IEnumerable<EdgeMergeConflict> conflicts) =>
        conflicts
            .SelectMany(conflict => conflict.Options
                .Where(option => option.IsRecommended)
                .Take(1)
                .Select(option => new ConflictResolutionChoice(conflict.ElementKey, option.Strategy)))
            .ToArray();

    private static DiagramNode? ApplyNodeChoice(NodeMergeConflict conflict, MergeResolutionStrategy strategy) =>
        strategy switch
        {
            MergeResolutionStrategy.KeepBase => conflict.BaseNode,
            MergeResolutionStrategy.KeepLeft => conflict.LeftNode,
            MergeResolutionStrategy.KeepRight => conflict.RightNode,
            MergeResolutionStrategy.Delete => null,
            _ => throw new InvalidOperationException($"Unsupported node resolution strategy '{strategy}'.")
        };

    private static DiagramEdge? ApplyEdgeChoice(EdgeMergeConflict conflict, MergeResolutionStrategy strategy) =>
        strategy switch
        {
            MergeResolutionStrategy.KeepBase => conflict.BaseEdge,
            MergeResolutionStrategy.KeepLeft => conflict.LeftEdge,
            MergeResolutionStrategy.KeepRight => conflict.RightEdge,
            MergeResolutionStrategy.Delete => null,
            _ => throw new InvalidOperationException($"Unsupported edge resolution strategy '{strategy}'.")
        };

    private static bool TryApplyNodePropertyChoices(
        NodeMergeConflict conflict,
        IReadOnlyCollection<ConflictResolutionChoice> choices,
        out DiagramNode? resolvedNode,
        out IReadOnlyCollection<AppliedConflictResolution> appliedResolutions)
    {
        resolvedNode = null;
        appliedResolutions = [];

        if (conflict.LeftNode is null || conflict.RightNode is null)
        {
            return false;
        }

        var choiceMap = BuildPropertyChoiceMap(choices);
        if (choiceMap.Count == 0)
        {
            return false;
        }

        var applied = new List<AppliedConflictResolution>();

        if (!TryResolveProperty("id", conflict.BaseNode?.Id, conflict.LeftNode.Id, conflict.RightNode.Id, false, choiceMap, applied, conflict.ElementKey, out var id) ||
            !TryResolveProperty("type", conflict.BaseNode?.Type, conflict.LeftNode.Type, conflict.RightNode.Type, false, choiceMap, applied, conflict.ElementKey, out var type) ||
            !TryResolveProperty("label", conflict.BaseNode?.Label, conflict.LeftNode.Label, conflict.RightNode.Label, true, choiceMap, applied, conflict.ElementKey, out var label) ||
            !TryResolveProperties(conflict, choiceMap, applied, out var properties))
        {
            return false;
        }

        resolvedNode = new DiagramNode
        {
            Id = id ?? string.Empty,
            Type = type ?? string.Empty,
            Label = label,
            Properties = properties
        };
        appliedResolutions = applied;
        return applied.Count > 0;
    }

    private static bool TryApplyEdgePropertyChoices(
        EdgeMergeConflict conflict,
        IReadOnlyCollection<ConflictResolutionChoice> choices,
        out DiagramEdge? resolvedEdge,
        out IReadOnlyCollection<AppliedConflictResolution> appliedResolutions)
    {
        resolvedEdge = null;
        appliedResolutions = [];

        if (conflict.LeftEdge is null || conflict.RightEdge is null)
        {
            return false;
        }

        var choiceMap = BuildPropertyChoiceMap(choices);
        if (choiceMap.Count == 0)
        {
            return false;
        }

        var applied = new List<AppliedConflictResolution>();

        if (!TryResolveProperty("id", conflict.BaseEdge?.Id, conflict.LeftEdge.Id, conflict.RightEdge.Id, false, choiceMap, applied, conflict.ElementKey, out var id) ||
            !TryResolveProperty("sourceId", conflict.BaseEdge?.SourceId, conflict.LeftEdge.SourceId, conflict.RightEdge.SourceId, false, choiceMap, applied, conflict.ElementKey, out var sourceId) ||
            !TryResolveProperty("targetId", conflict.BaseEdge?.TargetId, conflict.LeftEdge.TargetId, conflict.RightEdge.TargetId, false, choiceMap, applied, conflict.ElementKey, out var targetId) ||
            !TryResolveProperty("type", conflict.BaseEdge?.Type, conflict.LeftEdge.Type, conflict.RightEdge.Type, false, choiceMap, applied, conflict.ElementKey, out var type) ||
            !TryResolveProperty("label", conflict.BaseEdge?.Label, conflict.LeftEdge.Label, conflict.RightEdge.Label, true, choiceMap, applied, conflict.ElementKey, out var label) ||
            !TryResolveProperties(conflict, choiceMap, applied, out var properties))
        {
            return false;
        }

        resolvedEdge = new DiagramEdge
        {
            Id = id ?? string.Empty,
            SourceId = sourceId ?? string.Empty,
            TargetId = targetId ?? string.Empty,
            Type = type ?? string.Empty,
            Label = label,
            Properties = properties
        };
        appliedResolutions = applied;
        return applied.Count > 0;
    }

    private static Dictionary<string, ConflictResolutionChoice> BuildPropertyChoiceMap(
        IEnumerable<ConflictResolutionChoice> choices) =>
        choices
            .Where(choice => !string.IsNullOrWhiteSpace(choice.PropertyName))
            .GroupBy(choice => choice.PropertyName!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Last(), StringComparer.OrdinalIgnoreCase);

    private static bool TryResolveProperties(
        NodeMergeConflict conflict,
        IReadOnlyDictionary<string, ConflictResolutionChoice> choiceMap,
        ICollection<AppliedConflictResolution> applied,
        out Dictionary<string, string?> properties)
    {
        return TryResolvePropertiesCore(
            conflict.ElementKey,
            conflict.BaseNode?.Properties,
            conflict.LeftNode?.Properties ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase),
            conflict.RightNode?.Properties ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase),
            choiceMap,
            applied,
            out properties);
    }

    private static bool TryResolveProperties(
        EdgeMergeConflict conflict,
        IReadOnlyDictionary<string, ConflictResolutionChoice> choiceMap,
        ICollection<AppliedConflictResolution> applied,
        out Dictionary<string, string?> properties)
    {
        return TryResolvePropertiesCore(
            conflict.ElementKey,
            conflict.BaseEdge?.Properties,
            conflict.LeftEdge?.Properties ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase),
            conflict.RightEdge?.Properties ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase),
            choiceMap,
            applied,
            out properties);
    }

    private static bool TryResolvePropertiesCore(
        string elementKey,
        IReadOnlyDictionary<string, string?>? baseProperties,
        IReadOnlyDictionary<string, string?> leftProperties,
        IReadOnlyDictionary<string, string?> rightProperties,
        IReadOnlyDictionary<string, ConflictResolutionChoice> choiceMap,
        ICollection<AppliedConflictResolution> applied,
        out Dictionary<string, string?> properties)
    {
        properties = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var baseValues = baseProperties ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var keys = baseValues.Keys.Concat(leftProperties.Keys).Concat(rightProperties.Keys).Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var key in keys)
        {
            baseValues.TryGetValue(key, out var baseValue);
            leftProperties.TryGetValue(key, out var leftValue);
            rightProperties.TryGetValue(key, out var rightValue);

            if (!TryResolveProperty($"properties.{key}", baseValue, leftValue, rightValue, true, choiceMap, applied, elementKey, out var resolvedValue))
            {
                properties = default!;
                return false;
            }

            if (resolvedValue is not null)
            {
                properties[key] = resolvedValue;
            }
        }

        return true;
    }

    private static bool TryResolveProperty(
        string propertyName,
        string? baseValue,
        string? leftValue,
        string? rightValue,
        bool allowDelete,
        IReadOnlyDictionary<string, ConflictResolutionChoice> choiceMap,
        ICollection<AppliedConflictResolution> applied,
        string elementKey,
        out string? resolvedValue)
    {
        if (string.Equals(leftValue, rightValue, StringComparison.Ordinal))
        {
            resolvedValue = leftValue;
            return true;
        }

        if (choiceMap.TryGetValue(propertyName, out var choice))
        {
            if (!TryResolveChosenValue(choice.Strategy, baseValue, leftValue, rightValue, allowDelete, out resolvedValue))
            {
                return false;
            }

            applied.Add(new AppliedConflictResolution(elementKey, choice.Strategy, propertyName));
            return true;
        }

        if (string.Equals(baseValue, leftValue, StringComparison.Ordinal))
        {
            resolvedValue = rightValue;
            return true;
        }

        if (string.Equals(baseValue, rightValue, StringComparison.Ordinal))
        {
            resolvedValue = leftValue;
            return true;
        }

        resolvedValue = null;
        return false;
    }

    private static bool TryResolveChosenValue(
        MergeResolutionStrategy strategy,
        string? baseValue,
        string? leftValue,
        string? rightValue,
        bool allowDelete,
        out string? resolvedValue)
    {
        switch (strategy)
        {
            case MergeResolutionStrategy.KeepBase:
                resolvedValue = baseValue;
                return baseValue is not null || allowDelete;
            case MergeResolutionStrategy.KeepLeft:
                resolvedValue = leftValue;
                return leftValue is not null || allowDelete;
            case MergeResolutionStrategy.KeepRight:
                resolvedValue = rightValue;
                return rightValue is not null || allowDelete;
            case MergeResolutionStrategy.Delete:
                if (!allowDelete)
                {
                    resolvedValue = null;
                    return false;
                }

                resolvedValue = null;
                return true;
            default:
                throw new InvalidOperationException($"Unsupported resolution strategy '{strategy}'.");
        }
    }
}
