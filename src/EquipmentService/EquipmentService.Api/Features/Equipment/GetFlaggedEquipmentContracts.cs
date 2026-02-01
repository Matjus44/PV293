using Shared.Contracts.Enums;

namespace EquipmentService.Api.Features.Equipment;

public record GetFlaggedEquipmentResponse(
    Guid Id,
    string Identifier,
    string Name,
    EquipmentType Type,
    string? Location,
    int ConsecutiveFailureCount,
    string FlagReason,
    DateTime? CalibrationValidUntil
);
