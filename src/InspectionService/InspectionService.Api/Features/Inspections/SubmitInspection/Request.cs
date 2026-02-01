using Shared.Contracts.Enums;

namespace InspectionService.Api.Features.Inspections.SubmitInspection;

public record MeasurementInput(
    Guid ParameterId,
    string ParameterName,
    string MeasuredValue
);

public record Request(
    Guid ProductId,
    Guid? EquipmentId,
    SourceType SourceType,
    string? Inspector,
    string? Notes,
    List<MeasurementInput> Measurements
);
