using Shared.Contracts.Enums;

namespace EquipmentService.Api.Features.Equipment;

public record GetAllEquipmentResponse(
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
    DateTime UpdatedAt
);
