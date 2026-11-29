using SemiTest.Domain.Common;

namespace SemiTest.Domain.Execution;

public class TestRun : Entity
{
    private readonly List<StepResult> _stepResults = new();

    public int DeviceId { get; private set; }
    public int SpecificationId { get; private set; }
    public string SpecificationCode { get; private set; } = string.Empty;
    public int SpecificationVersion { get; private set; }
    public TestRunStatus Status { get; private set; } = TestRunStatus.Created;
    public OverallResult OverallResult { get; private set; } = OverallResult.Undetermined;
    public string? StatusReason { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public IReadOnlyCollection<StepResult> StepResults => _stepResults.AsReadOnly();

    private TestRun() { } // EF Core

    public TestRun(
        int deviceId,
        int specificationId,
        string specificationCode,
        int specificationVersion)
    {
        if (deviceId <= 0)
            throw new DomainException("Valid DeviceId is required.");

        if (specificationId <= 0)
            throw new DomainException("Valid SpecificationId is required.");

        if (string.IsNullOrWhiteSpace(specificationCode))
            throw new DomainException("Specification code cannot be empty.");

        DeviceId = deviceId;
        SpecificationId = specificationId;
        SpecificationCode = specificationCode.Trim();
        SpecificationVersion = specificationVersion;
        Status = TestRunStatus.Created;
        OverallResult = OverallResult.Undetermined;
        CreatedAt = DateTime.UtcNow;
    }

    public void MarkValidating()
    {
        EnsureTransitionAllowed(TestRunStatus.Validating);
        Status = TestRunStatus.Validating;
    }

    public void RejectSpecification(string reason)
    {
        EnsureTransitionAllowed(TestRunStatus.Rejected);
        Status = TestRunStatus.Rejected;
        OverallResult = OverallResult.Faulted;
        StatusReason = reason;
        CompletedAt = DateTime.UtcNow;
    }

    public void MarkSafetyChecking()
    {
        EnsureTransitionAllowed(TestRunStatus.SafetyChecking);
        Status = TestRunStatus.SafetyChecking;
    }

    public void RejectSafety(string reason)
    {
        EnsureTransitionAllowed(TestRunStatus.Rejected);
        Status = TestRunStatus.Rejected;
        OverallResult = OverallResult.Faulted;
        StatusReason = reason;
        CompletedAt = DateTime.UtcNow;
    }

    public void MarkReady()
    {
        EnsureTransitionAllowed(TestRunStatus.Ready);
        Status = TestRunStatus.Ready;
    }

    public void StartExecution()
    {
        EnsureTransitionAllowed(TestRunStatus.Running);
        Status = TestRunStatus.Running;
        StartedAt = DateTime.UtcNow;
    }

    public void RecordStepResult(StepResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (Status != TestRunStatus.Running)
            throw new DomainException($"Cannot record step results when test run is in '{Status}' state.");

        _stepResults.Add(result);
    }

    public void CompleteExecution()
    {
        EnsureTransitionAllowed(TestRunStatus.Completed);
        Status = TestRunStatus.Completed;
        CompletedAt = DateTime.UtcNow;

        if (_stepResults.Count == 0)
        {
            OverallResult = OverallResult.Undetermined;
        }
        else if (_stepResults.Any(r => r.Status == TestStepStatus.Faulted))
        {
            OverallResult = OverallResult.Faulted;
        }
        else if (_stepResults.Any(r => r.Status == TestStepStatus.Failed))
        {
            OverallResult = OverallResult.Failed;
        }
        else
        {
            OverallResult = OverallResult.Passed;
        }
    }

    public void MarkFaulted(string reason)
    {
        Status = TestRunStatus.Faulted;
        OverallResult = OverallResult.Faulted;
        StatusReason = reason;
        CompletedAt = DateTime.UtcNow;
    }

    public void Abort(string reason)
    {
        Status = TestRunStatus.Aborted;
        OverallResult = OverallResult.Aborted;
        StatusReason = reason;
        CompletedAt = DateTime.UtcNow;
    }

    private void EnsureTransitionAllowed(TestRunStatus target)
    {
        var isAllowed = (Status, target) switch
        {
            (TestRunStatus.Created, TestRunStatus.Validating) => true,
            (TestRunStatus.Validating, TestRunStatus.Rejected) => true,
            (TestRunStatus.Validating, TestRunStatus.SafetyChecking) => true,
            (TestRunStatus.SafetyChecking, TestRunStatus.Rejected) => true,
            (TestRunStatus.SafetyChecking, TestRunStatus.Ready) => true,
            (TestRunStatus.Ready, TestRunStatus.Running) => true,
            (TestRunStatus.Running, TestRunStatus.Completed) => true,
            (TestRunStatus.Running, TestRunStatus.Faulted) => true,
            (TestRunStatus.Running, TestRunStatus.Aborted) => true,
            _ => false
        };

        if (!isAllowed)
        {
            throw new DomainException($"Illegal state transition from '{Status}' to '{target}'.");
        }
    }
}
