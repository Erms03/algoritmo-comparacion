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

        var nodeChoiceMap = nodeChoices.ToDictionary(choice => choice.ElementKey, StringComparer.OrdinalIgnoreCase);
        var edgeChoiceMap = edgeChoices.ToDictionary(choice => choice.ElementKey, StringComparer.OrdinalIgnoreCase);

        foreach (var conflict in analysis.NodeConflicts)
        {
            if (!nodeChoiceMap.TryGetValue(conflict.ElementKey, out var choice))
            {
                remainingNodeConflicts.Add(conflict);
                continue;
            }

            var resolvedNode = ApplyNodeChoice(conflict, choice.Strategy);
            if (resolvedNode is not null)
            {
                resolvedNodes.Add(resolvedNode);
            }

            appliedNodeResolutions.Add(new AppliedConflictResolution(conflict.ElementKey, choice.Strategy));
        }

        foreach (var conflict in analysis.EdgeConflicts)
        {
            if (!edgeChoiceMap.TryGetValue(conflict.ElementKey, out var choice))
            {
                remainingEdgeConflicts.Add(conflict);
                continue;
            }

            var resolvedEdge = ApplyEdgeChoice(conflict, choice.Strategy);
            if (resolvedEdge is not null)
            {
                resolvedEdges.Add(resolvedEdge);
            }

            appliedEdgeResolutions.Add(new AppliedConflictResolution(conflict.ElementKey, choice.Strategy));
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
}
