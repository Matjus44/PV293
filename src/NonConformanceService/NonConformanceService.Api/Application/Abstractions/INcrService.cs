using NonConformanceService.Api.Application.DTOs;
using NonConformanceService.Api.Domain.Entities;

namespace NonConformanceService.Api.Application.Abstractions;

/// <summary>
/// Application service interface for NCR lifecycle management.
/// Defines all operations for managing Non-Conformance Reports and their corrective actions.
/// </summary>
public interface INcrService
{
    /// <summary>Retrieves all NCRs with their corrective actions.</summary>
    Task<IEnumerable<NonConformanceReport>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Retrieves a specific NCR by ID.</summary>
    Task<NonConformanceReport?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Retrieves all open (non-closed) NCRs.</summary>
    Task<IEnumerable<NonConformanceReport>> GetOpenAsync(CancellationToken ct = default);

    /// <summary>Assigns an investigator to an NCR.</summary>
    Task AssignAsync(Guid ncrId, string assignedTo, CancellationToken ct = default);

    /// <summary>Records the root cause and category for an NCR.</summary>
    Task RecordRootCauseAsync(Guid ncrId, string rootCause, Shared.Contracts.Enums.RootCauseCategory category,
        CancellationToken ct = default);

    /// <summary>Decides the disposition for an NCR (Rework, Scrap, UseAsIs).</summary>
    Task DecideDispositionAsync(Guid ncrId, Shared.Contracts.Enums.Disposition disposition,
        CancellationToken ct = default);

    /// <summary>Approves a UseAsIs disposition.</summary>
    Task ApproveDispositionAsync(Guid ncrId, string approvedBy, CancellationToken ct = default);

    /// <summary>Adds a corrective action to an NCR.</summary>
    Task<Guid> AddCorrectiveActionAsync(Guid ncrId, string description,
        Shared.Contracts.Enums.CorrectiveActionType type, string assignedTo, DateTime? dueDate,
        CancellationToken ct = default);

    /// <summary>Marks a corrective action as implemented.</summary>
    Task ImplementCorrectiveActionAsync(Guid ncrId, Guid actionId, CancellationToken ct = default);

    /// <summary>Starts work on a corrective action (transitions to InProgress).</summary>
    Task StartCorrectiveActionAsync(Guid ncrId, Guid actionId, string startedBy, CancellationToken ct = default);

    /// <summary>Retrieves all corrective actions for an NCR.</summary>
    Task<IEnumerable<CorrectiveAction>> GetCorrectiveActionsAsync(Guid ncrId, CancellationToken ct = default);

    /// <summary>Updates corrective action details.</summary>
    Task UpdateCorrectiveActionAsync(Guid ncrId, Guid actionId, string? description, string? assignedTo,
        DateTime? dueDate, CancellationToken ct = default);

    /// <summary>Requests verification/re-inspection for an NCR.</summary>
    Task RequestVerificationAsync(Guid ncrId, string reason, CancellationToken ct = default);

    /// <summary>Closes an NCR after all required steps are complete.</summary>
    Task CloseAsync(Guid ncrId, Shared.Contracts.Enums.Disposition disposition, string closedBy,
        CancellationToken ct = default);

    /// <summary>Creates a new NCR for a failed inspection.</summary>
    Task<Guid> CreateAsync(Guid inspectionId, Guid productId, string? notes = null, CancellationToken ct = default);

    /// <summary>Retrieves detected systemic issues based on root cause recurrence.</summary>
    Task<IEnumerable<SystemicIssue>> GetSystemicIssuesAsync(CancellationToken ct = default);
}