namespace EquipmentService.Api.Domain.Entities;

public class CalibrationRecord
{
    public Guid Id { get; set; }
    
    public Guid EquipmentId { get; set; }

    public DateTime CalibratedAt { get; set; }

    public required string CalibratedBy { get; set; }

    public DateTime ValidUntil { get; set; }

    public string? CertificateReference { get; set; }
    
    public string? Notes { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public Equipment? Equipment { get; set; }
}