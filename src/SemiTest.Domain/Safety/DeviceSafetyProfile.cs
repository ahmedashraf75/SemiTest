using SemiTest.Domain.Common;

namespace SemiTest.Domain.Safety;

public class DeviceSafetyProfile : Entity
{
    public string Name { get; private set; } = string.Empty;
    public string DeviceModel { get; private set; } = string.Empty;
    public decimal MaxVoltageVolts { get; private set; }
    public decimal MaxCurrentAmperes { get; private set; }
    public decimal MaxPowerWatts { get; private set; }

    private DeviceSafetyProfile() { } // EF Core

    public DeviceSafetyProfile(
        string name,
        string deviceModel,
        decimal maxVoltageVolts,
        decimal maxCurrentAmperes,
        decimal maxPowerWatts)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Safety profile name cannot be empty.");

        if (string.IsNullOrWhiteSpace(deviceModel))
            throw new DomainException("Safety profile target device model cannot be empty.");

        if (maxVoltageVolts <= 0)
            throw new DomainException("Maximum voltage must be greater than zero.");

        if (maxCurrentAmperes <= 0)
            throw new DomainException("Maximum current must be greater than zero.");

        if (maxPowerWatts <= 0)
            throw new DomainException("Maximum power dissipation must be greater than zero.");

        Name = name.Trim();
        DeviceModel = deviceModel.Trim();
        MaxVoltageVolts = maxVoltageVolts;
        MaxCurrentAmperes = maxCurrentAmperes;
        MaxPowerWatts = maxPowerWatts;
    }

    public SafetyCheckResult ValidateConditions(TestConditions conditions)
    {
        var violations = new List<string>();

        try
        {
            var voltage = conditions.VoltageInVolts;
            if (voltage > MaxVoltageVolts)
            {
                violations.Add($"Stimulus voltage {voltage} V exceeds safety limit of {MaxVoltageVolts} V.");
            }

            if (conditions.CurrentInAmperes.HasValue)
            {
                var current = conditions.CurrentInAmperes.Value;
                if (current > MaxCurrentAmperes)
                {
                    violations.Add($"Stimulus current {current} A exceeds safety limit of {MaxCurrentAmperes} A.");
                }

                var power = voltage * current;
                if (power > MaxPowerWatts)
                {
                    violations.Add($"Calculated power dissipation {power} W exceeds safety limit of {MaxPowerWatts} W.");
                }
            }
        }
        catch (ArgumentException ex)
        {
            violations.Add($"Invalid test condition unit: {ex.Message}");
        }

        if (violations.Count > 0)
        {
            return SafetyCheckResult.Rejected(
                $"Device safety profile '{Name}' rejected the test conditions.",
                violations);
        }

        return SafetyCheckResult.Approved();
    }
}
