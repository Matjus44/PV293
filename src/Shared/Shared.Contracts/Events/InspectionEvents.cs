using Shared.Contracts.Enums;

namespace Shared.Contracts.Events;

// Inspection Service Events

public record InspectionSubmitted : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid InspectionId { get; init; }
    public required Guid ProductId { get; init; }
    public Guid? EquipmentId { get; init; }
    public required SourceType SourceType { get; init; }
}

public record InspectionPassed : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid InspectionId { get; init; }
    public required Guid ProductId { get; init; }
    public Guid? EquipmentId { get; init; }
}

public record InspectionFailed : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid InspectionId { get; init; }
    public required Guid ProductId { get; init; }
    public Guid? EquipmentId { get; init; }
    public required FailedMeasurement[] FailedMeasurements { get; init; }
}

public record FailedMeasurement
{
    public required Guid ParameterId { get; init; }
    public required string ParameterName { get; init; }
    public required string MeasuredValue { get; init; }
    public string? ExpectedValue { get; init; }
    public string? Tolerance { get; init; }
    public string? DeviationNote { get; init; }
}

public record InspectionCompleted : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid InspectionId { get; init; }
    public required Guid ProductId { get; init; }
    public Guid? EquipmentId { get; init; }
    public required InspectionStatus Status { get; init; }
}

public record InspectionRejected : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid InspectionId { get; init; }
    public Guid? EquipmentId { get; init; }
    public required string Reason { get; init; }
}

public record EquipmentChosen : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid InspectionId { get; init; }
    public required Guid EquipmentId { get; init; }
    public required string EquipmentIdentifier { get; init; }
}

public record InspectionDataRecorded : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid InspectionId { get; init; }
    public required Guid ProductId { get; init; }
    public required int MeasurementCount { get; init; }
}

public record EquipmentApproved : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid InspectionId { get; init; }
    public required Guid EquipmentId { get; init; }
}

public record EquipmentRejected : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid InspectionId { get; init; }
    public required Guid EquipmentId { get; init; }
    public required string Reason { get; init; }
}

public record InspectionEvaluated : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid InspectionId { get; init; }
    public required Guid ProductId { get; init; }
    public required int PassedCount { get; init; }
    public required int FailedCount { get; init; }
}

public record EvaluationResultRecorded : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid InspectionId { get; init; }
    public required bool AllPassed { get; init; }
}
