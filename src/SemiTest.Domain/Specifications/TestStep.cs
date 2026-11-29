using SemiTest.Domain.Common;

namespace SemiTest.Domain.Specifications;

public class TestStep : Entity
{
    public int SpecificationId { get; private set; }
    public string StepCode { get; private set; } = string.Empty;
    public string Parameter { get; private set; } = string.Empty;
    public string Unit { get; private set; } = string.Empty;
    public decimal Minimum { get; private set; }
    public decimal Maximum { get; private set; }
    public int SequenceNumber { get; private set; }
    public StimulusCondition? Stimulus { get; private set; }

    private TestStep() { } // EF Core

    public TestStep(
        string stepCode,
        string parameter,
        string unit,
        decimal minimum,
        decimal maximum,
        int sequenceNumber,
        StimulusCondition? stimulus = null)
    {
        if (string.IsNullOrWhiteSpace(stepCode))
            throw new DomainException("Step code cannot be empty.");

        if (string.IsNullOrWhiteSpace(parameter))
            throw new DomainException("Step parameter cannot be empty.");

        if (string.IsNullOrWhiteSpace(unit))
            throw new DomainException("Step measurement unit cannot be empty.");

        if (minimum > maximum)
            throw new DomainException($"Step '{stepCode}': Minimum limit ({minimum}) cannot be greater than maximum ({maximum}).");

        StepCode = stepCode.Trim();
        Parameter = parameter.Trim().ToLowerInvariant();
        Unit = unit.Trim();
        Minimum = minimum;
        Maximum = maximum;
        SequenceNumber = sequenceNumber;
        Stimulus = stimulus;
    }

    public MeasurementLimit GetLimit() => new(Minimum, Maximum, Unit);

    public void AssignSpecification(int specificationId)
    {
        SpecificationId = specificationId;
    }
}
