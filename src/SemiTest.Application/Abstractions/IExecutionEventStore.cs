using SemiTest.Domain.Traceability;

namespace SemiTest.Application.Abstractions;

public interface IExecutionEventStore
{
    Task AppendEventAsync(ExecutionEvent evt, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExecutionEvent>> GetEventsForRunAsync(int testRunId, CancellationToken cancellationToken = default);
}
