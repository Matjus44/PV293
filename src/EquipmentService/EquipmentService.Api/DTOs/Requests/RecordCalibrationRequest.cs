namespace EquipmentService.Api.DTOs.Requests;

public record RecordCalibrationRequest
{
    public DateTime? CalibratedAt { get; init; } // defaults to now if not provided
    public required string CalibratedBy { get; init; }
    public required DateTime ValidUntil { get; init; }
    public string? CertificateReference { get; init; }
    public string? Notes { get; init; }
}