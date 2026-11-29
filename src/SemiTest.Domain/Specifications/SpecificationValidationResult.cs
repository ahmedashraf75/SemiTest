namespace SemiTest.Domain.Specifications;

public class SpecificationValidationResult
{
    public bool IsValid => Errors.Count == 0;
    public IReadOnlyList<string> Errors { get; }

    private SpecificationValidationResult(IEnumerable<string> errors)
    {
        Errors = errors.ToList();
    }

    public static SpecificationValidationResult Success() => new(Enumerable.Empty<string>());

    public static SpecificationValidationResult Failure(IEnumerable<string> errors) => new(errors);

    public static SpecificationValidationResult Failure(string error) => new(new[] { error });
}
