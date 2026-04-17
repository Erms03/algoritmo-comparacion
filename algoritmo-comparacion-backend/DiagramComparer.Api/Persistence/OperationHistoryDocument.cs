using DiagramComparer.Core.Models;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace DiagramComparer.Api.Persistence;

public sealed record OperationHistoryDocument
{
    [BsonId]
    public string Id { get; init; } = string.Empty;

    [BsonRepresentation(BsonType.String)]
    public OperationHistoryType OperationType { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public string Summary { get; init; } = string.Empty;

    public OperationHistoryMetrics Metrics { get; init; } = new();

    public string RequestJson { get; init; } = "{}";

    public string ResponseJson { get; init; } = "{}";
}
