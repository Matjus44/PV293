using Shared.Contracts.Enums;

namespace EquipmentService.Api.Features.Equipment;

public record GetEquipmentCalibrationRecordDto(
    Guid Id,
    DateTime CalibratedAt,
    string CalibratedBy,
    DateTime ValidUntil,
    string? CertificateReference,
    string? Notes,
    DateTime CreatedAt
);

public record GetEquipmentMaintenanceEventDto(
    Guid Id,
    MaintenanceType Type,
    DateTime StartedAt,
    DateTime? CompletedAt,
    string PerformedBy,
    string Description,
    string? Notes,
    DateTime CreatedAt
);

public record GetEquipmentResponse(
    Guid Id,
    string Identifier,
    string Name,
    EquipmentType Type,
    string? Location,
    EquipmentStatus Status,
    int ConsecutiveFailureCount,
    DateTime? CalibrationValidUntil,
    bool IsCalibrationValid,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IEnumerable<GetEquipmentCalibrationRecordDto> CalibrationRecords,
    IEnumerable<GetEquipmentMaintenanceEventDto> MaintenanceEvents
);
