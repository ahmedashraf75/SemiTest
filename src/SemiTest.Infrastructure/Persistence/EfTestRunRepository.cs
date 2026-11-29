using Microsoft.EntityFrameworkCore;
using SemiTest.Application.Abstractions;
using SemiTest.Domain.Execution;

namespace SemiTest.Infrastructure.Persistence;

public class EfTestRunRepository : ITestRunRepository
{
    private readonly SemiTestDbContext _context;

    public EfTestRunRepository(SemiTestDbContext context)
    {
        _context = context;
    }

    public Task<TestRun?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.TestRuns
            .Include(r => r.StepResults)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<TestRun> AddAsync(TestRun run, CancellationToken cancellationToken = default)
    {
        _context.TestRuns.Add(run);
        await _context.SaveChangesAsync(cancellationToken);
        return run;
    }

    public async Task UpdateAsync(TestRun run, CancellationToken cancellationToken = default)
    {
        _context.TestRuns.Update(run);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TestRun>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.TestRuns
            .Include(r => r.StepResults)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
