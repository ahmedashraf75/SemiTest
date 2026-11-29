using SemiTest.Domain.Safety;
using SemiTest.Domain.Specifications;
using Xunit;

namespace SemiTest.Domain.Tests;

public class SafetyPolicyTests
{
    private readonly SafetyPolicy _policy = new();

    private static DeviceSafetyProfile CreateProfile(decimal maxV = 5.0m, decimal maxI = 1.0m, decimal maxP = 5.0m)
    {
        return new DeviceSafetyProfile("MOSFET-Safety", "DEMO-MOSFET", maxV, maxI, maxP);
    }

    [Fact]
    public void EvaluateSpecification_WhenConditionsAreWithinLimits_ReturnsApproved()
    {
        var profile = CreateProfile(maxV: 5.0m);
        var step = new TestStep(
            "LEAK-001",
            "leakage_current",
            "uA",
            0.0m,
            10.0m,
            1,
            new StimulusCondition(4.0m, "V"));

        var spec = new TestSpecification("MOSFET-SPEC", 1, "DEMO-MOSFET", new[] { step });

        var result = _policy.EvaluateSpecification(spec, profile);

        Assert.True(result.IsSafe);
        Assert.Null(result.RejectionReason);
    }

    [Fact]
    public void EvaluateSpecification_WhenVoltageExceedsLimit_ReturnsRejected()
    {
        var profile = CreateProfile(maxV: 5.0m);
        var step = new TestStep(
            "OVERVOLT-001",
            "leakage_current",
            "uA",
            0.0m,
            10.0m,
            1,
            new StimulusCondition(8.0m, "V")); // 8V > 5V max

        var spec = new TestSpecification("MOSFET-SPEC", 1, "DEMO-MOSFET", new[] { step });

        var result = _policy.EvaluateSpecification(spec, profile);

        Assert.False(result.IsSafe);
        Assert.NotEmpty(result.Violations);
        Assert.Contains("exceeds safety limit", result.Violations[0]);
    }

    [Fact]
    public void EvaluateSpecification_WhenDeviceModelMismatches_ReturnsRejected()
    {
        var profile = CreateProfile();
        var spec = new TestSpecification("DIODE-SPEC", 1, "DEMO-DIODE");

        var result = _policy.EvaluateSpecification(spec, profile);

        Assert.False(result.IsSafe);
        Assert.Contains("does not match", result.RejectionReason);
    }
}
