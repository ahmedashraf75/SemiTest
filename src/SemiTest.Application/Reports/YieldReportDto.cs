namespace SemiTest.Application.Reports;

public record YieldReportDto(
    int TotalRuns,
    int PassedRuns,
    int FailedRuns,
    int FaultedRuns,
    int AbortedRuns,
    decimal YieldPercentage,
    IReadOnlyDictionary<string, int> TopFailingSteps);
