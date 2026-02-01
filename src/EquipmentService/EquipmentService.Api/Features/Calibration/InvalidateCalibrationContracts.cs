namespace EquipmentService.Api.Features.Calibration;

public record InvalidateCalibrationRequest(
    string Reason,
    string? InvalidatedBy
);

public record InvalidateCalibrationResponse(
    Guid EquipmentId,
    string Identifier,
    string Reason,
    string? InvalidatedBy,
    DateTime InvalidatedAt
);
