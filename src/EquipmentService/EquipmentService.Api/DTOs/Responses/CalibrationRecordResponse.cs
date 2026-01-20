namespace EquipmentService.Api.DTOs.Responses;

public record CalibrationRecordResponse
{
    public Guid Id { get; init; }
    public Guid EquipmentId { get; init; }
    public DateTime CalibratedAt { get; init; }
    public required string CalibratedBy { get; init; }
    public DateTime ValidUntil { get; init; }
    public string? CertificateReference { get; init; }
    public string? Notes { get; init; }
    public DateTime CreatedAt { get; init; }
    public bool IsCurrentlyValid => ValidUntil > DateTime.UtcNow;
}