namespace SemiTest.Domain.Specifications;

public class SpecificationRules
{
    private static readonly HashSet<string> ValidUnits = new(StringComparer.OrdinalIgnoreCase)
    {
        "V", "mV", "kV",
        "A", "mA", "uA", "nA",
        "Ohm", "mOhm", "kOhm", "MOhm"
    };

    public SpecificationValidationResult Validate(TestSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);

        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(specification.SpecificationCode))
            errors.Add("SpecificationCode is required.");

        if (specification.Version < 1)
            errors.Add("Version must be at least 1.");

        if (string.IsNullOrWhiteSpace(specification.DeviceModel))
            errors.Add("DeviceModel is required.");

        if (specification.Steps.Count == 0)
        {
            errors.Add("Specification must contain at least one test step.");
            return SpecificationValidationResult.Failure(errors);
        }

        var duplicateStepCodes = specification.Steps
            .GroupBy(s => s.StepCode, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (duplicateStepCodes.Count > 0)
        {
            errors.Add($"Duplicate step codes detected: {string.Join(", ", duplicateStepCodes)}.");
        }

        foreach (var step in specification.Steps)
        {
            if (string.IsNullOrWhiteSpace(step.StepCode))
                errors.Add("Every step must have a StepCode.");

            if (string.IsNullOrWhiteSpace(step.Parameter))
                errors.Add($"Step '{step.StepCode}' is missing a Parameter.");

            if (!ValidUnits.Contains(step.Unit))
                errors.Add($"Step '{step.StepCode}' has an unsupported measurement unit '{step.Unit}'.");

            if (step.Minimum > step.Maximum)
                errors.Add($"Step '{step.StepCode}' has minimum ({step.Minimum}) greater than maximum ({step.Maximum}).");

            if (step.Stimulus is not null)
            {
                if (!ValidUnits.Contains(step.Stimulus.Unit))
                    errors.Add($"Step '{step.StepCode}' stimulus has unsupported voltage unit '{step.Stimulus.Unit}'.");

                if (step.Stimulus.Current.HasValue &&
                    (string.IsNullOrWhiteSpace(step.Stimulus.CurrentUnit) || !ValidUnits.Contains(step.Stimulus.CurrentUnit)))
                {
                    errors.Add($"Step '{step.StepCode}' stimulus specifies current without a valid current unit.");
                }
            }
        }

        return errors.Count == 0
            ? SpecificationValidationResult.Success()
            : SpecificationValidationResult.Failure(errors);
    }
}
