namespace EquipmentService.Api.Features.Equipment;

public record FlagEquipmentRequest(string Reason);

public record FlagEquipmentResponse(
    Guid Id,
    string Identifier,
    string Status,
    string FlagReason,
    DateTime FlaggedAt
);
