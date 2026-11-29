using SemiTest.Domain.Specifications;

namespace SemiTest.Domain.Measurements;

public class MeasurementEvaluator
{
    public EvaluationResult Evaluate(TestStep step, Measurement measurement)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(measurement);

        var limit = step.GetLimit();

        if (measurement.Quality != MeasurementQuality.Valid)
        {
            return EvaluationResult.Error(
                step.Unit,
                limit.Minimum,
                limit.Maximum,
                $"Measurement discarded due to instrument signal quality: {measurement.Quality}.",
                measurement.Value);
        }

        if (!string.Equals(step.Unit, measurement.Unit, StringComparison.OrdinalIgnoreCase))
        {
            return EvaluationResult.Error(
                step.Unit,
                limit.Minimum,
                limit.Maximum,
                $"Unit mismatch: test step requires '{step.Unit}' but instrument reported '{measurement.Unit}'.",
                measurement.Value);
        }

        if (!string.Equals(step.Parameter, measurement.Parameter, StringComparison.OrdinalIgnoreCase))
        {
            return EvaluationResult.Error(
                step.Unit,
                limit.Minimum,
                limit.Maximum,
                $"Parameter mismatch: step expected '{step.Parameter}' but instrument measured '{measurement.Parameter}'.",
                measurement.Value);
        }

        if (limit.IsSatisfiedBy(measurement.Value))
        {
            return EvaluationResult.Pass(measurement.Value, step.Unit, limit.Minimum, limit.Maximum);
        }

        return EvaluationResult.Fail(measurement.Value, step.Unit, limit.Minimum, limit.Maximum);
    }
}
