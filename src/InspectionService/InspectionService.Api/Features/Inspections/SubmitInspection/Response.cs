using Shared.Contracts.Enums;

namespace InspectionService.Api.Features.Inspections.SubmitInspection;

public record MeasurementResult(
    Guid ParameterId,
    string ParameterName,
    string MeasuredValue,
    bool Passed,
    string? DeviationNote
);

public record Response(
    Guid InspectionId,
    InspectionStatus Status,
    List<MeasurementResult> Measurements,
    string? RejectionReason
);
