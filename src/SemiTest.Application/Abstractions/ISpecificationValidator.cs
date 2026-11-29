using SemiTest.Domain.Specifications;

namespace SemiTest.Application.Abstractions;

public interface ISpecificationValidator
{
    Task<SpecificationValidationResult> ValidateStructuralAsync(string jsonContent, CancellationToken cancellationToken = default);
    Task<SpecificationValidationResult> ValidateAsync(TestSpecification specification, string? rawJson = null, CancellationToken cancellationToken = default);
}
