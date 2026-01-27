using Shared.Contracts.Enums;

namespace InspectionService.Api.Domain.Entities;

public class CachedEquipmentStatus
{
    public Guid EquipmentId { get; set; }

    public string Identifier { get; set; } = null!;

    public EquipmentStatus Status { get; set; }

    public DateTime? CalibrationValidUntil { get; set; }

    public DateTime SyncedAt { get; set; } = DateTime.UtcNow;

    public bool IsValidForInspection()
    {
        return Status == EquipmentStatus.Operational
               && CalibrationValidUntil.HasValue
               && CalibrationValidUntil.Value > DateTime.UtcNow;
    }
}
