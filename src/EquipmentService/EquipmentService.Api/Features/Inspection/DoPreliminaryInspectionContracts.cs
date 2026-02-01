namespace EquipmentService.Api.Features.Inspection;

public record DoPreliminaryInspectionRequest(
    string InspectedBy,
    string InspectionResult,
    string? Notes
);

public record DoPreliminaryInspectionResponse(
    Guid EquipmentId,
    string Identifier,
    string InspectedBy,
    string InspectionResult,
    string? Notes,
    DateTime InspectedAt
);
