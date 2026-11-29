using SemiTest.Domain.Execution;

namespace SemiTest.Application.TestRuns.ExecuteTestRun;

public record SimulationOptionsDto(
    bool SimulateOutOfSpec = false,
    bool SimulateDisconnection = false,
    bool SimulateTimeout = false,
    bool SimulateDegradedQuality = false);

public record ExecuteTestRunRequest(
    int DeviceId,
    int? SpecificationId = null,
    string? RawSpecificationJson = null,
    ExecutionOptions? Options = null,
    SimulationOptionsDto? Simulation = null);

public record StepResultDto(
    string StepCode,
    string Parameter,
    decimal? MeasuredValue,
    string Unit,
    decimal Minimum,
    decimal Maximum,
    string Status,
    string? Message,
    string? InstrumentId,
    DateTime MeasuredAt);

public record TestRunReportDto(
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
    IReadOnlyList<StepResultDto> StepResults);
