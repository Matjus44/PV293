using System.Collections.Generic;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Domain.Entities;

public class NonConformanceReport
{
    public Guid Id { get; set; }
    public Guid InspectionId { get; set; }
    public Guid ProductId { get; set; }
    public NcrStatus Status { get; set; }
    public string? AssignedTo { get; set; }
    public string? RootCause { get; set; }
    public RootCauseCategory? RootCauseCategory { get; set; }
    public Disposition? Disposition { get; set; }
    public string? DispositionApprovedBy { get; set; }
    public DateTime? DispositionApprovedAt { get; set; }
    public Guid? ReInspectionId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
    public string? Notes { get; set; }

    public ICollection<CorrectiveAction> CorrectiveActions { get; set; } = new List<CorrectiveAction>();
}
