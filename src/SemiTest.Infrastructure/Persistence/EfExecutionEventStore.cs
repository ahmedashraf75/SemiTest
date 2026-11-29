using Microsoft.EntityFrameworkCore;
using SemiTest.Application.Abstractions;
using SemiTest.Domain.Traceability;

namespace SemiTest.Infrastructure.Persistence;

public class EfExecutionEventStore : IExecutionEventStore
{
    private readonly SemiTestDbContext _context;

    public EfExecutionEventStore(SemiTestDbContext context)
    {
        _context = context;
    }

    public async Task AppendEventAsync(ExecutionEvent evt, CancellationToken cancellationToken = default)
    {
        _context.ExecutionEvents.Add(evt);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExecutionEvent>> GetEventsForRunAsync(int testRunId, CancellationToken cancellationToken = default)
    {
        return await _context.ExecutionEvents
            .Where(e => e.TestRunId == testRunId)
            .OrderBy(e => e.SequenceNumber)
            .ToListAsync(cancellationToken);
    }
}
