using SemiTest.Domain.Specifications;

namespace SemiTest.Application.Abstractions;

public interface ISpecificationRepository
{
    Task<TestSpecification?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<TestSpecification?> GetByCodeAndVersionAsync(string code, int version, CancellationToken cancellationToken = default);
    Task<TestSpecification> AddAsync(TestSpecification spec, CancellationToken cancellationToken = default);
    Task<int> GetMaxVersionAsync(string code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TestSpecification>> GetAllAsync(CancellationToken cancellationToken = default);
}
