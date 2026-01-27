using Shared.Contracts.Enums;

namespace EquipmentService.Api.Domain.Entities;

public class MaintenanceEvent
{
    public Guid Id { get; set; }
    
    public Guid EquipmentId { get; set; }
    
    public MaintenanceType Type { get; set; }
    
    public DateTime StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public required string PerformedBy { get; set; }

    public required string Description { get; set; }
    
    public string? Notes { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public Equipment? Equipment { get; set; }

    public bool IsInProgress => CompletedAt == null;

    public void Complete(string? notes = null)
    {
        CompletedAt = DateTime.UtcNow;
        if (notes != null)
        {
            Notes = notes;
        }
    }
}