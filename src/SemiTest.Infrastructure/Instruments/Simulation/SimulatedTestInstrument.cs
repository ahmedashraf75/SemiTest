using SemiTest.Application.Abstractions;
using SemiTest.Domain.Measurements;

namespace SemiTest.Infrastructure.Instruments.Simulation;

public class SimulatedInstrumentConfig
{
    public bool SimulateDisconnection { get; set; } = false;
    public bool SimulateTimeout { get; set; } = false;
    public bool SimulateDegradedQuality { get; set; } = false;
    public bool SimulateOutOfSpec { get; set; } = false;
    public int ArtificialDelayMs { get; set; } = 30;
}

public class SimulatedTestInstrument : ITestInstrument
{
    private readonly SimulatedInstrumentConfig _config;
    private readonly Random _random = new(42);

    public string InstrumentId => "SIM-SMU-2400";

    public SimulatedTestInstrument(SimulatedInstrumentConfig? config = null)
    {
        _config = config ?? new SimulatedInstrumentConfig();
    }

    public async Task<Measurement> MeasureAsync(MeasurementRequest request, CancellationToken cancellationToken = default)
    {
        if (_config.SimulateDisconnection)
        {
            throw new InvalidOperationException($"[Hardware Fault] Instrument '{InstrumentId}' disconnected: GPIB bus communication lost.");
        }

        if (_config.SimulateTimeout)
        {
            await Task.Delay(10000, cancellationToken);
            throw new TimeoutException($"[Timeout] Instrument '{InstrumentId}' did not respond within measurement window.");
        }

        var delay = Math.Max(10, request.SettleTimeMs + _config.ArtificialDelayMs);
        await Task.Delay(delay, cancellationToken);

        var quality = _config.SimulateDegradedQuality ? MeasurementQuality.Degraded : MeasurementQuality.Valid;

        decimal value = request.Parameter.ToLowerInvariant() switch
        {
            "leakage_current" => GenerateLeakageCurrent(_config.SimulateOutOfSpec),
            "resistance" or "on_resistance" => GenerateResistance(_config.SimulateOutOfSpec),
            "threshold_voltage" or "v_th" => GenerateThresholdVoltage(_config.SimulateOutOfSpec),
            "breakdown_voltage" or "v_br" => GenerateBreakdownVoltage(_config.SimulateOutOfSpec),
            "forward_voltage" or "v_f" => GenerateForwardVoltage(_config.SimulateOutOfSpec),
            _ => GenerateGenericValue(request.StimulusVoltage, _config.SimulateOutOfSpec)
        };

        var unit = InferUnitForParameter(request.Parameter);

        return new Measurement(
            request.Parameter,
            value,
            unit,
            InstrumentId,
            quality);
    }

    public Task ResetAsync(CancellationToken cancellationToken = default)
    {
        // Simulated instrument reset (*RST command)
        _config.SimulateDisconnection = false;
        _config.SimulateTimeout = false;
        _config.SimulateDegradedQuality = false;
        _config.SimulateOutOfSpec = false;
        return Task.CompletedTask;
    }

    public void Configure(bool simulateOutOfSpec = false, bool simulateDisconnection = false, bool simulateTimeout = false, bool simulateDegradedQuality = false)
    {
        _config.SimulateOutOfSpec = simulateOutOfSpec;
        _config.SimulateDisconnection = simulateDisconnection;
        _config.SimulateTimeout = simulateTimeout;
        _config.SimulateDegradedQuality = simulateDegradedQuality;
    }

    private decimal GenerateLeakageCurrent(bool outOfSpec)
    {
        // Normal: 0.1 - 4.5 uA; OutOfSpec: 15.0 - 50.0 uA
        if (outOfSpec)
            return Math.Round((decimal)(15.0 + _random.NextDouble() * 35.0), 3);

        return Math.Round((decimal)(0.1 + _random.NextDouble() * 3.5), 3);
    }

    private decimal GenerateResistance(bool outOfSpec)
    {
        // Normal: 15 - 30 mOhm; OutOfSpec: 45 - 90 mOhm
        if (outOfSpec)
            return Math.Round((decimal)(45.0 + _random.NextDouble() * 45.0), 2);

        return Math.Round((decimal)(18.0 + _random.NextDouble() * 8.0), 2);
    }

    private decimal GenerateThresholdVoltage(bool outOfSpec)
    {
        // Normal: 1.8 - 2.5 V; OutOfSpec: 3.8 - 4.5 V
        if (outOfSpec)
            return Math.Round((decimal)(3.8 + _random.NextDouble() * 0.7), 2);

        return Math.Round((decimal)(2.0 + _random.NextDouble() * 0.4), 2);
    }

    private decimal GenerateBreakdownVoltage(bool outOfSpec)
    {
        // Normal: 60 - 75 V; OutOfSpec: 30 - 45 V
        if (outOfSpec)
            return Math.Round((decimal)(30.0 + _random.NextDouble() * 15.0), 1);

        return Math.Round((decimal)(65.0 + _random.NextDouble() * 8.0), 1);
    }

    private decimal GenerateForwardVoltage(bool outOfSpec)
    {
        // Normal: 0.65 - 0.75 V; OutOfSpec: 1.2 - 1.8 V
        if (outOfSpec)
            return Math.Round((decimal)(1.2 + _random.NextDouble() * 0.6), 3);

        return Math.Round((decimal)(0.68 + _random.NextDouble() * 0.05), 3);
    }

    private decimal GenerateGenericValue(decimal stimulus, bool outOfSpec)
    {
        return outOfSpec ? stimulus * 2.5m : stimulus * 0.98m;
    }

    private static string InferUnitForParameter(string parameter) => parameter.ToLowerInvariant() switch
    {
        "leakage_current" => "uA",
        "resistance" or "on_resistance" => "mOhm",
        "threshold_voltage" or "v_th" or "breakdown_voltage" or "v_br" or "forward_voltage" or "v_f" => "V",
        _ => "V"
    };
}
