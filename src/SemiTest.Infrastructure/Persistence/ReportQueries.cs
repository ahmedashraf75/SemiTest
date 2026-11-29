using Microsoft.EntityFrameworkCore;
using SemiTest.Application.Reports;
using SemiTest.Domain.Execution;

namespace SemiTest.Infrastructure.Persistence;

public class ReportQueries
{
    private readonly SemiTestDbContext _context;

    public ReportQueries(SemiTestDbContext context)
    {
        _context = context;
    }

    public async Task<YieldReportDto> GetYieldReportAsync(CancellationToken cancellationToken = default)
    {
        var runs = await _context.TestRuns
            .Include(r => r.StepResults)
            .ToListAsync(cancellationToken);

        var total = runs.Count;
        var passed = runs.Count(r => r.OverallResult == OverallResult.Passed);
        var failed = runs.Count(r => r.OverallResult == OverallResult.Failed);
        var faulted = runs.Count(r => r.OverallResult == OverallResult.Faulted);
        var aborted = runs.Count(r => r.OverallResult == OverallResult.Aborted);

        var yieldPct = total > 0
            ? Math.Round((decimal)passed / total * 100m, 2)
            : 0m;

        var topFailing = runs
            .SelectMany(r => r.StepResults)
            .Where(s => s.Status == TestStepStatus.Failed)
            .GroupBy(s => s.StepCode)
            .ToDictionary(g => g.Key, g => g.Count());

        return new YieldReportDto(
            total,
            passed,
            failed,
            faulted,
            aborted,
            yieldPct,
            topFailing);
    }
}
