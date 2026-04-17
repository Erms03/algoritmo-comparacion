using System.Text.Json;
using System.Text.Json.Serialization;
using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Services;

public sealed class OperationHistoryService(IOperationHistoryRepository repository) : IOperationHistoryService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<OperationHistoryEntry> RecordAsync(
        OperationHistoryType operationType,
        object request,
        object response,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(response);

        var entry = new OperationHistoryEntry
        {
            Id = Guid.NewGuid().ToString("N"),
            OperationType = operationType,
            CreatedAtUtc = DateTime.UtcNow,
            Summary = BuildSummary(response),
            Metrics = BuildMetrics(response),
            RequestJson = JsonSerializer.Serialize(request, SerializerOptions),
            ResponseJson = JsonSerializer.Serialize(response, SerializerOptions)
        };

        await repository.SaveAsync(entry, cancellationToken);
        return entry;
    }

    public Task<OperationHistoryEntry?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return repository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<OperationHistorySummary>> ListAsync(
        int limit,
        OperationHistoryType? operationType = null,
        CancellationToken cancellationToken = default)
    {
        var safeLimit = Math.Clamp(limit, 1, 100);
        var entries = await repository.ListAsync(safeLimit, operationType, cancellationToken);

        return entries
            .Select(entry => new OperationHistorySummary
            {
                Id = entry.Id,
                OperationType = entry.OperationType,
                CreatedAtUtc = entry.CreatedAtUtc,
                Summary = entry.Summary,
                Metrics = entry.Metrics
            })
            .ToArray();
    }

    private static string BuildSummary(object response) =>
        response switch
        {
            DiagramComparisonResult comparison =>
                $"Similarity {comparison.SimilarityScore:F2}; nodes +{comparison.AddedNodes.Count}/-{comparison.RemovedNodes.Count}/~{comparison.ModifiedNodes.Count}, edges +{comparison.AddedEdges.Count}/-{comparison.RemovedEdges.Count}/~{comparison.ModifiedEdges.Count}.",
            DiagramMergeAnalysisResult mergeAnalysis =>
                $"Merge analysis with {mergeAnalysis.NodeConflicts.Count} node conflicts and {mergeAnalysis.EdgeConflicts.Count} edge conflicts.",
            DiagramMergeResolutionResult mergeResolution =>
                $"{(mergeResolution.IsFullyResolved ? "Resolved" : "Partially resolved")} merge with {mergeResolution.AppliedNodeResolutions.Count} node resolutions, {mergeResolution.AppliedEdgeResolutions.Count} edge resolutions, {mergeResolution.RemainingNodeConflicts.Count} remaining node conflicts, and {mergeResolution.RemainingEdgeConflicts.Count} remaining edge conflicts.",
            _ => "Operation completed."
        };

    private static OperationHistoryMetrics BuildMetrics(object response) =>
        response switch
        {
            DiagramComparisonResult comparison => new OperationHistoryMetrics
            {
                SimilarityScore = comparison.SimilarityScore,
                AddedNodes = comparison.AddedNodes.Count,
                RemovedNodes = comparison.RemovedNodes.Count,
                ModifiedNodes = comparison.ModifiedNodes.Count,
                AddedEdges = comparison.AddedEdges.Count,
                RemovedEdges = comparison.RemovedEdges.Count,
                ModifiedEdges = comparison.ModifiedEdges.Count
            },
            DiagramMergeAnalysisResult mergeAnalysis => new OperationHistoryMetrics
            {
                HasConflicts = mergeAnalysis.HasConflicts,
                NodeConflicts = mergeAnalysis.NodeConflicts.Count,
                EdgeConflicts = mergeAnalysis.EdgeConflicts.Count
            },
            DiagramMergeResolutionResult mergeResolution => new OperationHistoryMetrics
            {
                IsFullyResolved = mergeResolution.IsFullyResolved,
                NodeConflicts = mergeResolution.RemainingNodeConflicts.Count,
                EdgeConflicts = mergeResolution.RemainingEdgeConflicts.Count,
                AppliedNodeResolutions = mergeResolution.AppliedNodeResolutions.Count,
                AppliedEdgeResolutions = mergeResolution.AppliedEdgeResolutions.Count
            },
            _ => new OperationHistoryMetrics()
        };
}
