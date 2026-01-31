using System.Collections.Generic;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Domain.Entities;

/// <summary>
/// Represents a Non-Conformance Report (NCR) that tracks quality issues
/// from detection through investigation, disposition, and closure.
/// </summary>
public class NonConformanceReport
{
    /// <summary>Unique identifier for the NCR.</summary>
    public Guid Id { get; set; }
    
    /// <summary>Reference to the inspection that triggered this NCR.</summary>
    public Guid InspectionId { get; set; }
    
    /// <summary>Reference to the product associated with this NCR.</summary>
    public Guid ProductId { get; set; }
    
    /// <summary>Current status in the NCR lifecycle.</summary>
    public NcrStatus Status { get; set; }
    
    /// <summary>Person assigned to investigate this NCR.</summary>
    public string? AssignedTo { get; set; }
    
    /// <summary>Description of the identified root cause.</summary>
    public string? RootCause { get; set; }
    
    /// <summary>Category classification of the root cause.</summary>
    public RootCauseCategory? RootCauseCategory { get; set; }
    
    /// <summary>Decided disposition (Rework, Scrap, UseAsIs, etc.).</summary>
    public Disposition? Disposition { get; set; }
    
    /// <summary>Person who approved the disposition (for UseAsIs).</summary>
    public string? DispositionApprovedBy { get; set; }
    
    /// <summary>Timestamp when disposition was approved.</summary>
    public DateTime? DispositionApprovedAt { get; set; }
    
    /// <summary>Reference to re-inspection scheduled for verification.</summary>
    public Guid? ReInspectionId { get; set; }
    
    /// <summary>When the NCR was created.</summary>
    public DateTime CreatedAt { get; set; }
    
    /// <summary>When the NCR was last updated.</summary>
    public DateTime UpdatedAt { get; set; }
    
    /// <summary>When the NCR was closed.</summary>
    public DateTime? ClosedAt { get; set; }
    
    /// <summary>Person who closed the NCR.</summary>
    public string? ClosedBy { get; set; }
    
    /// <summary>Additional notes or comments.</summary>
    public string? Notes { get; set; }

    /// <summary>Collection of corrective actions associated with this NCR.</summary>
    public ICollection<CorrectiveAction> CorrectiveActions { get; set; } = new List<CorrectiveAction>();
}
