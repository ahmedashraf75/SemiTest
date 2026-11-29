using SemiTest.Domain.Common;

namespace SemiTest.Domain.Specifications;

public class TestSpecification : Entity
{
    private readonly List<TestStep> _steps = new();

    public string SpecificationCode { get; private set; } = string.Empty;
    public int Version { get; private set; }
    public string DeviceModel { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public IReadOnlyCollection<TestStep> Steps => _steps.AsReadOnly();

    private TestSpecification() { } // EF Core

    public TestSpecification(
        string specificationCode,
        int version,
        string deviceModel,
        IEnumerable<TestStep>? steps = null)
    {
        if (string.IsNullOrWhiteSpace(specificationCode))
            throw new DomainException("Specification code cannot be empty.");

        if (version < 1)
            throw new DomainException("Specification version must be 1 or greater.");

        if (string.IsNullOrWhiteSpace(deviceModel))
            throw new DomainException("Specification target device model cannot be empty.");

        SpecificationCode = specificationCode.Trim();
        Version = version;
        DeviceModel = deviceModel.Trim();
        CreatedAt = DateTime.UtcNow;

        if (steps != null)
        {
            foreach (var step in steps)
            {
                AddStep(step);
            }
        }
    }

    public void AddStep(TestStep step)
    {
        ArgumentNullException.ThrowIfNull(step);

        if (_steps.Any(s => s.StepCode.Equals(step.StepCode, StringComparison.OrdinalIgnoreCase)))
            throw new DomainException($"Specification already contains a step with code '{step.StepCode}'.");

        _steps.Add(step);
    }
}
