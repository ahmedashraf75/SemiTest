namespace SemiTest.Domain.Measurements;

public record Measurement
{
    public string Parameter { get; init; }
    public decimal Value { get; init; }
    public string Unit { get; init; }
    public string InstrumentId { get; init; }
    public MeasurementQuality Quality { get; init; }
    public DateTime Timestamp { get; init; }

    public Measurement(
        string parameter,
        decimal value,
        string unit,
        string instrumentId,
        MeasurementQuality quality = MeasurementQuality.Valid,
        DateTime? timestamp = null)
    {
        Parameter = parameter;
        Value = value;
        Unit = unit;
        InstrumentId = instrumentId;
        Quality = quality;
        Timestamp = timestamp ?? DateTime.UtcNow;
    }
}
