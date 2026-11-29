using SemiTest.Application.Abstractions;
using SemiTest.Domain.Safety;
using SemiTest.Domain.Specifications;

namespace SemiTest.Infrastructure.Safety;

public class SafetyChecker : ISafetyChecker
{
    private readonly IDeviceRepository _deviceRepository;
    private readonly SafetyPolicy _policy = new();

    public SafetyChecker(IDeviceRepository deviceRepository)
    {
        _deviceRepository = deviceRepository;
    }

    public async Task<SafetyCheckResult> CheckSpecificationAsync(
        TestSpecification spec,
        int deviceId,
        CancellationToken cancellationToken = default)
    {
        var profile = await _deviceRepository.GetSafetyProfileForDeviceAsync(deviceId, cancellationToken);
        if (profile is null)
        {
            return SafetyCheckResult.Rejected($"No active safety profile configured for device ID {deviceId}.");
        }

        return _policy.EvaluateSpecification(spec, profile);
    }

    public async Task<SafetyCheckResult> CheckStepAsync(
        TestStep step,
        int deviceId,
        CancellationToken cancellationToken = default)
    {
        var profile = await _deviceRepository.GetSafetyProfileForDeviceAsync(deviceId, cancellationToken);
        if (profile is null)
        {
            return SafetyCheckResult.Rejected($"No active safety profile configured for device ID {deviceId}.");
        }

        return _policy.EvaluateStep(step, profile);
    }
}
