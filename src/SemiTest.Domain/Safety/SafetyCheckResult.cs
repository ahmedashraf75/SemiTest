namespace SemiTest.Domain.Safety;

public class SafetyCheckResult
{
    public bool IsSafe { get; }
    public string? RejectionReason { get; }
    public IReadOnlyList<string> Violations { get; }

    private SafetyCheckResult(bool isSafe, string? rejectionReason, IEnumerable<string>? violations = null)
    {
        IsSafe = isSafe;
        RejectionReason = rejectionReason;
        Violations = violations?.ToList() ?? new List<string>();
    }

    public static SafetyCheckResult Approved() => new(true, null);

    public static SafetyCheckResult Rejected(string reason, IEnumerable<string>? violations = null)
    {
        return new SafetyCheckResult(false, reason, violations);
    }
}
