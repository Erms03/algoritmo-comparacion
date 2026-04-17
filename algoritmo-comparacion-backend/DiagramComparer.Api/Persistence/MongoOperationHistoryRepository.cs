using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace DiagramComparer.Api.Persistence;

public sealed class MongoOperationHistoryRepository : IOperationHistoryRepository
{
    private readonly IMongoCollection<OperationHistoryDocument> _collection;

    public MongoOperationHistoryRepository(IOptions<MongoHistoryOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var value = options.Value;
        var client = new MongoClient(value.ConnectionString);
        var database = client.GetDatabase(value.DatabaseName);
        _collection = database.GetCollection<OperationHistoryDocument>(value.CollectionName);
    }

    public Task SaveAsync(OperationHistoryEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return _collection.InsertOneAsync(Map(entry), cancellationToken: cancellationToken);
    }

    public async Task<OperationHistoryEntry?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var document = await _collection.Find(history => history.Id == id).FirstOrDefaultAsync(cancellationToken);
        return document is null ? null : Map(document);
    }

    public async Task<IReadOnlyCollection<OperationHistoryEntry>> ListAsync(
        int limit,
        OperationHistoryType? operationType = null,
        CancellationToken cancellationToken = default)
    {
        var safeLimit = Math.Clamp(limit, 1, 100);
        var filter = operationType is null
            ? Builders<OperationHistoryDocument>.Filter.Empty
            : Builders<OperationHistoryDocument>.Filter.Eq(history => history.OperationType, operationType.Value);

        var documents = await _collection
            .Find(filter)
            .SortByDescending(history => history.CreatedAtUtc)
            .Limit(safeLimit)
            .ToListAsync(cancellationToken);

        return documents.Select(Map).ToArray();
    }

    private static OperationHistoryDocument Map(OperationHistoryEntry entry) =>
        new()
        {
            Id = entry.Id,
            OperationType = entry.OperationType,
            CreatedAtUtc = entry.CreatedAtUtc,
            Summary = entry.Summary,
            Metrics = entry.Metrics,
            RequestJson = entry.RequestJson,
            ResponseJson = entry.ResponseJson
        };

    private static OperationHistoryEntry Map(OperationHistoryDocument document) =>
        new()
        {
            Id = document.Id,
            OperationType = document.OperationType,
            CreatedAtUtc = document.CreatedAtUtc,
            Summary = document.Summary,
            Metrics = document.Metrics,
            RequestJson = document.RequestJson,
            ResponseJson = document.ResponseJson
        };
}
