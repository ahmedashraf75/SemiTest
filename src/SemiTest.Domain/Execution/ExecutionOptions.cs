namespace SemiTest.Domain.Execution;

public record ExecutionOptions(
    bool StopOnFirstFailure = false,
    int StepDelayMs = 50);
