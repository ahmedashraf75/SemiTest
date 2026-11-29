using SemiTest.Domain.Common;

namespace SemiTest.Domain.Execution;

public class StepResult : Entity
{
    public int TestRunId { get; private set; }
    public int TestStepId { get; private set; }
    public string StepCode { get; private set; } = string.Empty;
    public string Parameter { get; private set; } = string.Empty;
    public decimal? MeasuredValue { get; private set; }
    public string Unit { get; private set; } = string.Empty;
    public decimal Minimum { get; private set; }
    public decimal Maximum { get; private set; }
    public TestStepStatus Status { get; private set; }
    public string? EvaluationMessage { get; private set; }
    public string? InstrumentId { get; private set; }
    public DateTime MeasuredAt { get; private set; }

    private StepResult() { } // EF Core

    public StepResult(
        int testStepId,
        string stepCode,
        string parameter,
        decimal? measuredValue,
        string unit,
        decimal minimum,
        decimal maximum,
        TestStepStatus status,
        string? evaluationMessage,
        string? instrumentId)
    {
        TestStepId = testStepId;
        StepCode = stepCode;
        Parameter = parameter;
        MeasuredValue = measuredValue;
        Unit = unit;
        Minimum = minimum;
        Maximum = maximum;
        Status = status;
        EvaluationMessage = evaluationMessage;
        InstrumentId = instrumentId;
        MeasuredAt = DateTime.UtcNow;
    }

    public void AssignTestRun(int testRunId)
    {
        TestRunId = testRunId;
    }
}
