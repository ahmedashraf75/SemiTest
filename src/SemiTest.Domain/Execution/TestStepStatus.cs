namespace SemiTest.Domain.Execution;

public enum TestStepStatus
{
    Pending = 1,
    Running = 2,
    Passed = 3,
    Failed = 4,
    Skipped = 5,
    Faulted = 6
}
