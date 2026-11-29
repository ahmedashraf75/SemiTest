using SemiTest.Domain.Common;
using SemiTest.Domain.Execution;
using Xunit;

namespace SemiTest.Domain.Tests;

public class TestRunStateMachineTests
{
    [Fact]
    public void TestRun_NormalProgression_PassesSuccessfully()
    {
        var run = new TestRun(1, 10, "SPEC-001", 1);
        Assert.Equal(TestRunStatus.Created, run.Status);

        run.MarkValidating();
        Assert.Equal(TestRunStatus.Validating, run.Status);

        run.MarkSafetyChecking();
        Assert.Equal(TestRunStatus.SafetyChecking, run.Status);

        run.MarkReady();
        Assert.Equal(TestRunStatus.Ready, run.Status);

        run.StartExecution();
        Assert.Equal(TestRunStatus.Running, run.Status);
        Assert.NotNull(run.StartedAt);

        var stepResult = new StepResult(
            testStepId: 101,
            stepCode: "LEAK-001",
            parameter: "leakage_current",
            measuredValue: 2.5m,
            unit: "uA",
            minimum: 0.0m,
            maximum: 10.0m,
            status: TestStepStatus.Passed,
            evaluationMessage: "Pass",
            instrumentId: "SIM-001");

        run.RecordStepResult(stepResult);
        run.CompleteExecution();

        Assert.Equal(TestRunStatus.Completed, run.Status);
        Assert.Equal(OverallResult.Passed, run.OverallResult);
        Assert.NotNull(run.CompletedAt);
    }

    [Fact]
    public void TestRun_WhenStepFails_OverallResultIsFailed()
    {
        var run = new TestRun(1, 10, "SPEC-001", 1);
        run.MarkValidating();
        run.MarkSafetyChecking();
        run.MarkReady();
        run.StartExecution();

        var passStep = new StepResult(101, "S1", "p", 1.0m, "uA", 0, 5, TestStepStatus.Passed, null, "SIM");
        var failStep = new StepResult(102, "S2", "p", 9.0m, "uA", 0, 5, TestStepStatus.Failed, null, "SIM");

        run.RecordStepResult(passStep);
        run.RecordStepResult(failStep);
        run.CompleteExecution();

        Assert.Equal(TestRunStatus.Completed, run.Status);
        Assert.Equal(OverallResult.Failed, run.OverallResult);
    }

    [Fact]
    public void TestRun_IllegalTransition_ThrowsDomainException()
    {
        var run = new TestRun(1, 10, "SPEC-001", 1);

        // Cannot jump directly from Created to Running
        Assert.Throws<DomainException>(() => run.StartExecution());
    }
}
