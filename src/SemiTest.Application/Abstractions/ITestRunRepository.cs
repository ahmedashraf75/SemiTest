using SemiTest.Domain.Execution;

namespace SemiTest.Application.Abstractions;

public interface ITestRunRepository
{
    Task<TestRun?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<TestRun> AddAsync(TestRun run, CancellationToken cancellationToken = default);
    Task UpdateAsync(TestRun run, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TestRun>> GetAllAsync(CancellationToken cancellationToken = default);
}
