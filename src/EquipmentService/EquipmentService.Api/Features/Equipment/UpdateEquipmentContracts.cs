using Shared.Contracts.Enums;

namespace EquipmentService.Api.Features.Equipment;

public record UpdateEquipmentRequest(
    string Identifier,
    string Name,
    string? Location
);

public record UpdateEquipmentResponse(
    Guid Id,
    string Identifier,
    string Name,
    EquipmentType Type,
    string? Location,
    EquipmentStatus Status,
    DateTime UpdatedAt
);
