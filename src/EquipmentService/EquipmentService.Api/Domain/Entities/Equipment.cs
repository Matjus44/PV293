using Shared.Contracts.Enums;

namespace EquipmentService.Api.Domain.Entities;

public class Equipment
{
    public Guid Id { get; set; }
    
    public required string Identifier { get; set; }

    public required string Name { get; set; }
    
    public EquipmentType Type { get; set; }
    
    public string? Location { get; set; }
    
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Operational;
    
    public int ConsecutiveFailureCount { get; set; } = 0;

    public DateTime? CalibrationValidUntil { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public bool IsDecommissioned { get; set; } = false;
    
    public DateTime? DecommissionedAt { get; set; }
    
    public ICollection<CalibrationRecord> CalibrationRecords { get; set; } = new List<CalibrationRecord>();
    public ICollection<MaintenanceEvent> MaintenanceEvents { get; set; } = new List<MaintenanceEvent>();
    
    public bool IsValidForInspection()
    {
        return Status == EquipmentStatus.Operational 
               && CalibrationValidUntil.HasValue 
               && CalibrationValidUntil.Value > DateTime.UtcNow
               && !IsDecommissioned;
    }
    
    public bool IsCalibrationExpired()
    {
        return CalibrationValidUntil.HasValue && CalibrationValidUntil.Value <= DateTime.UtcNow;
    }

    public bool RecordInspectionResult(bool passed, int flagThreshold = 5)
    {
        UpdatedAt = DateTime.UtcNow;
        
        if (passed)
        {
            ConsecutiveFailureCount = 0;
            return false;
        }
        
        ConsecutiveFailureCount++;
        return ConsecutiveFailureCount >= flagThreshold;
    }

    public void Flag()
    {
        Status = EquipmentStatus.Flagged;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkAsOperational()
    {
        Status = EquipmentStatus.Operational;
        ConsecutiveFailureCount = 0;
        UpdatedAt = DateTime.UtcNow;
    }

    public void StartMaintenance()
    {
        Status = EquipmentStatus.Maintenance;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Decommission()
    {
        IsDecommissioned = true;
        DecommissionedAt = DateTime.UtcNow;
        Status = EquipmentStatus.Offline;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateCalibrationValidity(DateTime validUntil)
    {
        CalibrationValidUntil = validUntil;
        UpdatedAt = DateTime.UtcNow;
    }
}