using Shared.Contracts.Enums;

namespace InspectionService.Api.Features.Inspections;

public record GetInspectionsInspectionSummary(
    Guid Id,
    Guid ProductId,
    Guid? EquipmentId,
    SourceType SourceType,
    InspectionStatus Status,
    DateTime CreatedAt,
    DateTime? CompletedAt
);

public record GetInspectionsResponse(
    List<GetInspectionsInspectionSummary> Inspections,
    int TotalCount
);
