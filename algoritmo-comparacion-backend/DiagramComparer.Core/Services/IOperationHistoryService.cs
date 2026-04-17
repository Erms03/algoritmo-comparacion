using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Services;

public interface IOperationHistoryService
{
    Task<OperationHistoryEntry> RecordAsync(
        OperationHistoryType operationType,
        object request,
        object response,
        CancellationToken cancellationToken = default);

    Task<OperationHistoryEntry?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<OperationHistorySummary>> ListAsync(
        int limit,
        OperationHistoryType? operationType = null,
        CancellationToken cancellationToken = default);
}
