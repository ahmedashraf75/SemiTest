using Microsoft.EntityFrameworkCore;
using SemiTest.Application.Abstractions;
using SemiTest.Domain.Specifications;

namespace SemiTest.Infrastructure.Persistence;

public class EfSpecificationRepository : ISpecificationRepository
{
    private readonly SemiTestDbContext _context;

    public EfSpecificationRepository(SemiTestDbContext context)
    {
        _context = context;
    }

    public Task<TestSpecification?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.TestSpecifications
            .Include(s => s.Steps)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public Task<TestSpecification?> GetByCodeAndVersionAsync(string code, int version, CancellationToken cancellationToken = default)
    {
        return _context.TestSpecifications
            .Include(s => s.Steps)
            .FirstOrDefaultAsync(s => s.SpecificationCode == code && s.Version == version, cancellationToken);
    }

    public async Task<TestSpecification> AddAsync(TestSpecification spec, CancellationToken cancellationToken = default)
    {
        _context.TestSpecifications.Add(spec);
        await _context.SaveChangesAsync(cancellationToken);
        return spec;
    }

    public async Task<int> GetMaxVersionAsync(string code, CancellationToken cancellationToken = default)
    {
        var max = await _context.TestSpecifications
            .Where(s => s.SpecificationCode == code)
            .MaxAsync(s => (int?)s.Version, cancellationToken);
        return max ?? 0;
    }

    public async Task<IReadOnlyList<TestSpecification>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.TestSpecifications
            .Include(s => s.Steps)
            .OrderBy(s => s.Id)
            .ToListAsync(cancellationToken);
    }
}
