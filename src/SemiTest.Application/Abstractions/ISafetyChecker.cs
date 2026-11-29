using SemiTest.Domain.Safety;
using SemiTest.Domain.Specifications;

namespace SemiTest.Application.Abstractions;

public interface ISafetyChecker
{
    Task<SafetyCheckResult> CheckSpecificationAsync(TestSpecification spec, int deviceId, CancellationToken cancellationToken = default);
    Task<SafetyCheckResult> CheckStepAsync(TestStep step, int deviceId, CancellationToken cancellationToken = default);
}
