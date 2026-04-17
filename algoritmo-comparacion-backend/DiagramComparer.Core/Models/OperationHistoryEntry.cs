namespace DiagramComparer.Core.Models;

public sealed record OperationHistoryEntry
{
    public string Id { get; init; } = string.Empty;

    public OperationHistoryType OperationType { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public string Summary { get; init; } = string.Empty;

    public OperationHistoryMetrics Metrics { get; init; } = new();

    public string RequestJson { get; init; } = "{}";

    public string ResponseJson { get; init; } = "{}";
}
