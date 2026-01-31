using Shared.Contracts.Enums;

namespace Shared.Contracts.Events;

// Non-Conformance Service Events

public record NcrCreated : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid NcrId { get; init; }
    public required Guid InspectionId { get; init; }
    public required Guid ProductId { get; init; }
}

public record NcrAssigned : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid NcrId { get; init; }
    public required string AssignedTo { get; init; }
}

public record RootCauseRecorded : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid NcrId { get; init; }
    public required string RootCause { get; init; }
    public required RootCauseCategory RootCauseCategory { get; init; }
}

public record DispositionDecided : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid NcrId { get; init; }
    public required Disposition Disposition { get; init; }
}

// Event published when approval for UseAsIs is requested
public record ApprovalRequested : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid NcrId { get; init; }
    public required Disposition Disposition { get; init; }
}

public record DispositionApproved : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid NcrId { get; init; }
    public required string ApprovedBy { get; init; }
}

public record CorrectiveActionDefined : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid NcrId { get; init; }
    public required Guid ActionId { get; init; }
    public required string Description { get; init; }
    public required CorrectiveActionType Type { get; init; }
    public required string AssignedTo { get; init; }
}

// Event published when corrective action work is started
public record CorrectiveActionStarted : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid NcrId { get; init; }
    public required Guid ActionId { get; init; }
    public required string StartedBy { get; init; }
}

public record CorrectiveActionImplemented : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid NcrId { get; init; }
    public required Guid ActionId { get; init; }
}

public record ReInspectionScheduled : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid NcrId { get; init; }
    public required Guid ProductId { get; init; }
    public required string Reason { get; init; }
}

public record NcrClosed : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid NcrId { get; init; }
    public required Disposition Disposition { get; init; }
    public required TimeSpan ResolutionTime { get; init; }
    public required string ClosedBy { get; init; }
}

public record SystemicIssueDetected : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required RootCauseCategory RootCauseCategory { get; init; }
    public required Guid[] AffectedProductIds { get; init; }
    public required Guid[] NcrIds { get; init; }
    public required int OccurrenceCount { get; init; }
}
