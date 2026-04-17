using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;

namespace DiagramComparer.Tests;

public sealed class OperationHistoryServiceTests
{
    [Fact]
    public async Task RecordAsync_ShouldPersistComparisonHistoryEntry()
    {
        var repository = new FakeOperationHistoryRepository();
        var service = new OperationHistoryService(repository);
        var request = new { left = "a", right = "b" };
        var response = new DiagramComparisonResult
        {
            SimilarityScore = 0.75,
            AddedNodes = [new DiagramNode { Id = "db", Type = "Database", Label = "MongoDB" }],
            ModifiedNodes =
            [
                new ModifiedNode(
                    "node:id:api",
                    DiagramComparer.Core.Models.MatchType.ExactId,
                    1.0,
                    new DiagramNode { Id = "api", Type = "Service", Label = "API" },
                    new DiagramNode { Id = "api", Type = "Service", Label = "API Gateway" },
                    [new PropertyChange("label", "API", "API Gateway")])
            ]
        };

        var entry = await service.RecordAsync(OperationHistoryType.Compare, request, response);

        Assert.Equal(OperationHistoryType.Compare, entry.OperationType);
        Assert.Contains("Similarity 0.75", entry.Summary);
        Assert.Equal(1, entry.Metrics.AddedNodes);
        Assert.Equal(1, entry.Metrics.ModifiedNodes);
        Assert.NotEmpty(entry.RequestJson);
        Assert.NotEmpty(entry.ResponseJson);
    }

    [Fact]
    public async Task ListAsync_ShouldReturnSummariesOrderedFromRepository()
    {
        var repository = new FakeOperationHistoryRepository();
        var service = new OperationHistoryService(repository);

        await repository.SaveAsync(new OperationHistoryEntry
        {
            Id = "1",
            OperationType = OperationHistoryType.Compare,
            CreatedAtUtc = new DateTime(2026, 4, 17, 10, 0, 0, DateTimeKind.Utc),
            Summary = "Comparison",
            Metrics = new OperationHistoryMetrics()
        });

        await repository.SaveAsync(new OperationHistoryEntry
        {
            Id = "2",
            OperationType = OperationHistoryType.MergeResolve,
            CreatedAtUtc = new DateTime(2026, 4, 17, 11, 0, 0, DateTimeKind.Utc),
            Summary = "Resolution",
            Metrics = new OperationHistoryMetrics { IsFullyResolved = true }
        });

        var summaries = await service.ListAsync(10);

        Assert.Equal(2, summaries.Count);
        Assert.Equal("2", summaries.First().Id);
        Assert.Equal(OperationHistoryType.MergeResolve, summaries.First().OperationType);
    }

    private sealed class FakeOperationHistoryRepository : IOperationHistoryRepository
    {
        private readonly List<OperationHistoryEntry> _entries = [];

        public Task SaveAsync(OperationHistoryEntry entry, CancellationToken cancellationToken = default)
        {
            _entries.RemoveAll(existing => existing.Id == entry.Id);
            _entries.Add(entry);
            _entries.Sort((left, right) => right.CreatedAtUtc.CompareTo(left.CreatedAtUtc));
            return Task.CompletedTask;
        }

        public Task<OperationHistoryEntry?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_entries.FirstOrDefault(entry => entry.Id == id));

        public Task<IReadOnlyCollection<OperationHistoryEntry>> ListAsync(
            int limit,
            OperationHistoryType? operationType = null,
            CancellationToken cancellationToken = default)
        {
            var entries = _entries
                .Where(entry => operationType is null || entry.OperationType == operationType.Value)
                .Take(limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<OperationHistoryEntry>>(entries);
        }
    }
}
