namespace SemiTest.Domain.Safety;

public record TestConditions(
    decimal Voltage,
    string VoltageUnit,
    decimal? Current = null,
    string? CurrentUnit = null)
{
    public decimal VoltageInVolts => VoltageUnit.ToUpperInvariant() switch
    {
        "V" => Voltage,
        "MV" => Voltage / 1000m,
        "KV" => Voltage * 1000m,
        _ => throw new ArgumentException($"Unsupported voltage unit: {VoltageUnit}")
    };

    public decimal? CurrentInAmperes => Current.HasValue
        ? CurrentUnit?.ToUpperInvariant() switch
        {
            "A" => Current.Value,
            "MA" => Current.Value / 1000m,
            "UA" => Current.Value / 1_000_000m,
            _ => throw new ArgumentException($"Unsupported current unit: {CurrentUnit}")
        }
        : null;
}
