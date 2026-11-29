using SemiTest.Domain.Measurements;

namespace SemiTest.Application.Abstractions;

public interface ITestInstrument
{
    string InstrumentId { get; }
    Task<Measurement> MeasureAsync(MeasurementRequest request, CancellationToken cancellationToken = default);
    Task ResetAsync(CancellationToken cancellationToken = default);
    void Configure(bool simulateOutOfSpec = false, bool simulateDisconnection = false, bool simulateTimeout = false, bool simulateDegradedQuality = false);
}
