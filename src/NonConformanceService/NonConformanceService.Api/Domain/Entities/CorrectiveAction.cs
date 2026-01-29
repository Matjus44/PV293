using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Domain.Entities;

public class CorrectiveAction
{
    public Guid Id { get; set; }
    public Guid NcrId { get; set; }
    public NonConformanceReport? Ncr { get; set; }
    public string Description { get; set; } = null!;
    public CorrectiveActionType Type { get; set; }
    public CorrectiveActionStatus Status { get; set; }
    public string AssignedTo { get; set; } = null!;
    public DateTime? DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

