using SemiTest.Domain.Common;

namespace SemiTest.Domain.Traceability;

public class ExecutionEvent : Entity
{
    public int TestRunId { get; private set; }
    public int SequenceNumber { get; private set; }
    public ExecutionEventType EventType { get; private set; }
    public string Details { get; private set; } = string.Empty;
    public DateTime OccurredAt { get; private set; }

    private ExecutionEvent() { } // EF Core

    public ExecutionEvent(
        int testRunId,
        int sequenceNumber,
        ExecutionEventType eventType,
        string details,
        DateTime? occurredAt = null)
    {
        if (sequenceNumber < 1)
            throw new DomainException("Event sequence number must be 1 or greater.");

        TestRunId = testRunId;
        SequenceNumber = sequenceNumber;
        EventType = eventType;
        Details = details ?? string.Empty;
        OccurredAt = occurredAt ?? DateTime.UtcNow;
    }
}
