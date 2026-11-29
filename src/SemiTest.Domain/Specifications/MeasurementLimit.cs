using SemiTest.Domain.Common;

namespace SemiTest.Domain.Specifications;

public record MeasurementLimit
{
    public decimal Minimum { get; init; }
    public decimal Maximum { get; init; }
    public string Unit { get; init; }

    public MeasurementLimit(decimal minimum, decimal maximum, string unit)
    {
        if (minimum > maximum)
            throw new DomainException($"Limit minimum ({minimum}) cannot exceed maximum ({maximum}).");

        if (string.IsNullOrWhiteSpace(unit))
            throw new DomainException("Measurement limit unit cannot be empty.");

        Minimum = minimum;
        Maximum = maximum;
        Unit = unit.Trim();
    }

    public bool IsSatisfiedBy(decimal value) => value >= Minimum && value <= Maximum;
}
