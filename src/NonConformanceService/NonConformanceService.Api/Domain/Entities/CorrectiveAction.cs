using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Domain.Entities;

/// <summary>
/// Represents a corrective action taken to address a non-conformance issue.
/// Tracks the action lifecycle from definition through implementation.
/// </summary>
public class CorrectiveAction
{
    /// <summary>Unique identifier for the corrective action.</summary>
    public Guid Id { get; set; }
    
    /// <summary>Reference to the parent NCR.</summary>
    public Guid NcrId { get; set; }
    
    /// <summary>Navigation property to the parent NCR.</summary>
    public NonConformanceReport? Ncr { get; set; }
    
    /// <summary>Description of what corrective action needs to be taken.</summary>
    public string Description { get; set; } = null!;
    
    /// <summary>Type of corrective action (Immediate, Preventive, etc.).</summary>
    public CorrectiveActionType Type { get; set; }
    
    /// <summary>Current status (Defined, InProgress, Implemented).</summary>
    public CorrectiveActionStatus Status { get; set; }
    
    /// <summary>Person assigned to implement this action.</summary>
    public string AssignedTo { get; set; } = null!;
    
    /// <summary>Target completion date.</summary>
    public DateTime? DueDate { get; set; }
    
    /// <summary>When the action was actually completed.</summary>
    public DateTime? CompletedAt { get; set; }
    
    /// <summary>Additional notes or comments.</summary>
    public string? Notes { get; set; }
    
    /// <summary>When the action was created.</summary>
    public DateTime CreatedAt { get; set; }
    
    /// <summary>When the action was last updated.</summary>
    public DateTime UpdatedAt { get; set; }
}
