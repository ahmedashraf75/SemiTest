namespace SemiTest.Domain.Traceability;

public enum ExecutionEventType
{
    TestRunCreated = 1,
    SpecificationValidated = 2,
    SpecificationRejected = 3,
    SafetyCheckPassed = 4,
    SafetyCheckRejected = 5,
    TestRunStarted = 6,
    TestStepStarted = 7,
    MeasurementReceived = 8,
    TestStepPassed = 9,
    TestStepFailed = 10,
    TestStepFaulted = 11,
    TestStepSkipped = 12,
    TestRunCompleted = 13,
    TestRunFaulted = 14,
    TestRunAborted = 15
}
