using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Services;

public interface IOperationHistoryRepository
{
    Task SaveAsync(OperationHistoryEntry entry, CancellationToken cancellationToken = default);

    Task<OperationHistoryEntry?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<OperationHistoryEntry>> ListAsync(
        int limit,
        OperationHistoryType? operationType = null,
        CancellationToken cancellationToken = default);
}
