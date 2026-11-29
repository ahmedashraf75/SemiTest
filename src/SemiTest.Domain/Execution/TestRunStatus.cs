namespace SemiTest.Domain.Execution;

public enum TestRunStatus
{
    Created = 1,
    Validating = 2,
    Rejected = 3,
    SafetyChecking = 4,
    Ready = 5,
    Running = 6,
    Completed = 7,
    Faulted = 8,
    Aborted = 9
}

public enum OverallResult
{
    Undetermined = 0,
    Passed = 1,
    Failed = 2,
    Faulted = 3,
    Aborted = 4
}
