namespace SemiTest.Application.Abstractions;

public record MeasurementRequest(
    string StepCode,
    string Parameter,
    decimal StimulusVoltage,
    string StimulusVoltageUnit,
    decimal? StimulusCurrent = null,
    string? StimulusCurrentUnit = null,
    int SettleTimeMs = 20);
