using SemiTest.Domain.Specifications;

namespace SemiTest.Domain.Safety;

public class SafetyPolicy
{
    public SafetyCheckResult EvaluateSpecification(TestSpecification specification, DeviceSafetyProfile profile)
    {
        ArgumentNullException.ThrowIfNull(specification);
        ArgumentNullException.ThrowIfNull(profile);

        if (!string.Equals(specification.DeviceModel, profile.DeviceModel, StringComparison.OrdinalIgnoreCase))
        {
            return SafetyCheckResult.Rejected(
                $"Specification device model '{specification.DeviceModel}' does not match safety profile target '{profile.DeviceModel}'.");
        }

        var allViolations = new List<string>();

        foreach (var step in specification.Steps.OrderBy(s => s.SequenceNumber))
        {
            if (step.Stimulus is null)
                continue;

            var conditions = new TestConditions(
                step.Stimulus.Voltage,
                step.Stimulus.Unit,
                step.Stimulus.Current,
                step.Stimulus.CurrentUnit);

            var stepCheck = profile.ValidateConditions(conditions);
            if (!stepCheck.IsSafe)
            {
                foreach (var violation in stepCheck.Violations)
                {
                    allViolations.Add($"Step '{step.StepCode}': {violation}");
                }
            }
        }

        if (allViolations.Count > 0)
        {
            return SafetyCheckResult.Rejected(
                $"Preflight safety check failed for specification '{specification.SpecificationCode}'.",
                allViolations);
        }

        return SafetyCheckResult.Approved();
    }

    public SafetyCheckResult EvaluateStep(TestStep step, DeviceSafetyProfile profile)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(profile);

        if (step.Stimulus is null)
            return SafetyCheckResult.Approved();

        var conditions = new TestConditions(
            step.Stimulus.Voltage,
            step.Stimulus.Unit,
            step.Stimulus.Current,
            step.Stimulus.CurrentUnit);

        var result = profile.ValidateConditions(conditions);
        if (!result.IsSafe)
        {
            return SafetyCheckResult.Rejected(
                $"Step '{step.StepCode}' failed per-command safety check.",
                result.Violations);
        }

        return SafetyCheckResult.Approved();
    }
}
