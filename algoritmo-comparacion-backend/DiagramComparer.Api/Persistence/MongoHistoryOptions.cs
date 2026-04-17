namespace DiagramComparer.Api.Persistence;

public sealed class MongoHistoryOptions
{
    public string ConnectionString { get; init; } = "mongodb://localhost:27017";

    public string DatabaseName { get; init; } = "diagram_comparer";

    public string CollectionName { get; init; } = "operation_history";
}
