using Shared.Contracts.Enums;

namespace InspectionService.Api.Domain.Entities;

public class Inspection
{
    public Guid Id { get; set; }

    public Guid ProductId { get; set; }

    public Guid? EquipmentId { get; set; }

    public SourceType SourceType { get; set; }

    public InspectionStatus Status { get; set; } = InspectionStatus.Pending;

    public string? Inspector { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }

    public ICollection<Measurement> Measurements { get; set; } = new List<Measurement>();
}
