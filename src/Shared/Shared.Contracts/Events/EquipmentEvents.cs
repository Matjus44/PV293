using Shared.Contracts.Enums;

namespace Shared.Contracts.Events;

// Equipment Service Events

public record EquipmentRegistered : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
    public required string Identifier { get; init; }
    public required string Name { get; init; }
    public required EquipmentType Type { get; init; }
    public string? Location { get; init; }
    public required EquipmentStatus Status { get; init; }
}

public record EquipmentUpdated : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
    public required string Identifier { get; init; }
    public required string Name { get; init; }
    public string? Location { get; init; }
}

public record EquipmentDecommissioned : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
}

public record EquipmentStatusChanged : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
    public required string Identifier { get; init; }
    public required EquipmentStatus Status { get; init; }
    public DateTime? CalibrationValidUntil { get; init; }
}

public record CalibrationRecorded : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
    public required Guid CalibrationRecordId { get; init; }
    public required DateTime CalibratedAt { get; init; }
    public required string CalibratedBy { get; init; }
    public required DateTime ValidUntil { get; init; }
    public string? CertificateReference { get; init; }
}

public record CalibrationExpired : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
}

public record CalibrationInvalidated : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
    public required DateTime ExpiredAt { get; init; }
}

public record EquipmentFlagged : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
    public required string Reason { get; init; }
    public required int ConsecutiveFailureCount { get; init; }
}

public record MaintenanceStarted : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
    public required Guid MaintenanceEventId { get; init; }
    public required MaintenanceType MaintenanceType { get; init; }
    public required string PerformedBy { get; init; }
}

public record MaintenanceCompleted : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
    public required Guid MaintenanceEventId { get; init; }
}

public record EquipmentOperational : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
}

public record EquipmentInspected : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
    public required string InspectedBy { get; init; }
    public required string InspectionResult { get; init; }
    public string? Notes { get; init; }
}

public record CalibrationInvalidated : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid EquipmentId { get; init; }
    public required string Reason { get; init; }
    public string? InvalidatedBy { get; init; }
}
