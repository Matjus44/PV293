namespace EquipmentService.Api.Features.Calibration;

public record RecordCalibrationRequest(
    DateTime? CalibratedAt,
    string CalibratedBy,
    DateTime ValidUntil,
    string? CertificateReference,
    string? Notes
);

public record RecordCalibrationResponse(
    Guid Id,
    Guid EquipmentId,
    DateTime CalibratedAt,
    string CalibratedBy,
    DateTime ValidUntil,
    string? CertificateReference,
    string? Notes,
    DateTime CreatedAt
);
