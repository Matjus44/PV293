using Shared.Contracts.Enums;

namespace InspectionService.Api.Features.Inspections;

public record GetInspectionMeasurementDto(
    Guid Id,
    Guid ParameterId,
    string ParameterName,
    string MeasuredValue,
    bool? Passed,
    string? DeviationNote
);

public record GetInspectionResponse(
    Guid Id,
    Guid ProductId,
    Guid? EquipmentId,
    SourceType SourceType,
    InspectionStatus Status,
    string? Inspector,
    string? Notes,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    List<GetInspectionMeasurementDto> Measurements
);
