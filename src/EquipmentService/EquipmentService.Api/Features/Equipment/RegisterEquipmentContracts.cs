using Shared.Contracts.Enums;

namespace EquipmentService.Api.Features.Equipment;

public record RegisterEquipmentRequest(
    string Identifier,
    string Name,
    EquipmentType Type,
    string? Location
);

public record RegisterEquipmentResponse(
    Guid Id,
    string Identifier,
    string Name,
    EquipmentType Type,
    string? Location,
    EquipmentStatus Status,
    DateTime CreatedAt
);
