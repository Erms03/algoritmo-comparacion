namespace DiagramComparer.Core.Models;

public sealed record OperationHistorySummary
{
    public string Id { get; init; } = string.Empty;

    public OperationHistoryType OperationType { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public string Summary { get; init; } = string.Empty;

    public OperationHistoryMetrics Metrics { get; init; } = new();
}
