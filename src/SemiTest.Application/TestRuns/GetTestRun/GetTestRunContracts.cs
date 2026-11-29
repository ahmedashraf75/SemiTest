namespace SemiTest.Application.TestRuns.GetTestRun;

public record ExecutionEventDto(
    int Id,
    int TestRunId,
    int SequenceNumber,
    string EventType,
    string Details,
    DateTime OccurredAt);

public record TestRunSummaryDto(
    int TestRunId,
    int DeviceId,
    string SpecificationCode,
    int SpecificationVersion,
    string Status,
    string OverallResult,
    string? StatusReason,
    DateTime CreatedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    int TotalSteps,
    int PassedSteps,
    int FailedSteps);
