using SemiTest.Domain.Measurements;
using SemiTest.Domain.Specifications;
using Xunit;

namespace SemiTest.Domain.Tests;

public class MeasurementEvaluatorTests
{
    private readonly MeasurementEvaluator _evaluator = new();

    private static TestStep CreateStep(decimal min, decimal max, string unit = "uA", string param = "leakage_current")
    {
        return new TestStep("LEAK-001", param, unit, min, max, 1);
    }

    [Fact]
    public void Evaluate_WhenMeasurementIsWithinLimits_ReturnsPassed()
    {
        var step = CreateStep(0.0m, 10.0m, "uA");
        var measurement = new Measurement("leakage_current", 4.2m, "uA", "SIM-001", MeasurementQuality.Valid);

        var result = _evaluator.Evaluate(step, measurement);

        Assert.Equal(EvaluationStatus.Passed, result.Status);
        Assert.Equal(4.2m, result.MeasuredValue);
    }

    [Fact]
    public void Evaluate_WhenMeasurementExceedsMaximum_ReturnsFailed()
    {
        var step = CreateStep(0.0m, 10.0m, "uA");
        var measurement = new Measurement("leakage_current", 12.5m, "uA", "SIM-001", MeasurementQuality.Valid);

        var result = _evaluator.Evaluate(step, measurement);

        Assert.Equal(EvaluationStatus.Failed, result.Status);
    }

    [Fact]
    public void Evaluate_WhenMeasurementBelowMinimum_ReturnsFailed()
    {
        var step = CreateStep(10.0m, 20.0m, "V", "voltage");
        var measurement = new Measurement("voltage", 8.0m, "V", "SIM-001", MeasurementQuality.Valid);

        var result = _evaluator.Evaluate(step, measurement);

        Assert.Equal(EvaluationStatus.Failed, result.Status);
    }

    [Fact]
    public void Evaluate_WhenUnitsDoNotMatch_ReturnsError()
    {
        var step = CreateStep(0.0m, 10.0m, "uA");
        var measurement = new Measurement("leakage_current", 5.0m, "mA", "SIM-001", MeasurementQuality.Valid);

        var result = _evaluator.Evaluate(step, measurement);

        Assert.Equal(EvaluationStatus.Error, result.Status);
        Assert.Contains("Unit mismatch", result.Message);
    }

    [Fact]
    public void Evaluate_WhenMeasurementQualityIsDegraded_ReturnsError()
    {
        var step = CreateStep(0.0m, 10.0m, "uA");
        var measurement = new Measurement("leakage_current", 5.0m, "uA", "SIM-001", MeasurementQuality.Degraded);

        var result = _evaluator.Evaluate(step, measurement);

        Assert.Equal(EvaluationStatus.Error, result.Status);
        Assert.Contains("quality", result.Message, StringComparison.OrdinalIgnoreCase);
    }
}
