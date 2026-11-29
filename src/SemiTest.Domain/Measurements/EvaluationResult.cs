namespace SemiTest.Domain.Measurements;

public enum EvaluationStatus
{
    Passed = 1,
    Failed = 2,
    Error = 3
}

public class EvaluationResult
{
    public EvaluationStatus Status { get; }
    public decimal? MeasuredValue { get; }
    public string Unit { get; }
    public decimal Minimum { get; }
    public decimal Maximum { get; }
    public string Message { get; }

    private EvaluationResult(
        EvaluationStatus status,
        decimal? measuredValue,
        string unit,
        decimal minimum,
        decimal maximum,
        string message)
    {
        Status = status;
        MeasuredValue = measuredValue;
        Unit = unit;
        Minimum = minimum;
        Maximum = maximum;
        Message = message;
    }

    public static EvaluationResult Pass(decimal value, string unit, decimal min, decimal max)
    {
        return new EvaluationResult(
            EvaluationStatus.Passed,
            value,
            unit,
            min,
            max,
            $"Measurement {value} {unit} is within limits [{min}, {max}] {unit}.");
    }

    public static EvaluationResult Fail(decimal value, string unit, decimal min, decimal max)
    {
        return new EvaluationResult(
            EvaluationStatus.Failed,
            value,
            unit,
            min,
            max,
            $"Measurement {value} {unit} is outside limits [{min}, {max}] {unit}.");
    }

    public static EvaluationResult Error(string unit, decimal min, decimal max, string reason, decimal? value = null)
    {
        return new EvaluationResult(
            EvaluationStatus.Error,
            value,
            unit,
            min,
            max,
            reason);
    }
}
