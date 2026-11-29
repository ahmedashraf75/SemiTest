namespace SemiTest.Domain.Specifications;

public record StimulusCondition(
    decimal Voltage,
    string Unit,
    decimal? Current = null,
    string? CurrentUnit = null);
