using MassTransit;
using Microsoft.EntityFrameworkCore;
using NonConformanceService.Api.Application.Abstractions;
using NonConformanceService.Api.Application.DTOs;
using NonConformanceService.Api.Domain.Entities;
using NonConformanceService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace NonConformanceService.Api.Services;

/// <summary>
/// Application service implementing NCR lifecycle management.
/// Handles state transitions, event publishing, and business rule enforcement.
/// </summary>
public class NcrService : INcrService
{
    private readonly NcrDbContext _db;
    private readonly IPublishEndpoint _publisher;

    /// <summary>
    /// Number of NCRs with the same root cause category within 30 days 
    /// that triggers a systemic issue alert.
    /// </summary>
    private const int RecurrenceThreshold = 3;

    public NcrService(NcrDbContext db, IPublishEndpoint publisher)
    {
        _db = db;
        _publisher = publisher;
    }

    /// <summary>
    /// Retrieves all Non-Conformance Reports (NCRs) with their corrective actions.
    /// </summary>
    public async Task<IEnumerable<NonConformanceReport>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.NonConformanceReports
            .Include(n => n.CorrectiveActions)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Retrieves a specific NCR by its ID.
    /// </summary>
    public async Task<NonConformanceReport?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.NonConformanceReports
            .Include(n => n.CorrectiveActions)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    /// <summary>
    /// Retrieves all open NCRs (excluding closed NCRs).
    /// </summary>
    public async Task<IEnumerable<NonConformanceReport>> GetOpenAsync(CancellationToken ct = default)
    {
        return await _db.NonConformanceReports
            .Where(x => x.Status != NcrStatus.Closed)
            .Include(n => n.CorrectiveActions)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Assigns an investigator to an NCR and changes its status to UnderInvestigation.
    /// </summary>
    public async Task AssignAsync(Guid ncrId, string assignedTo, CancellationToken ct = default)
    {
        var ncr = await _db.NonConformanceReports.FindAsync(new object[] { ncrId }, ct);
        if (ncr == null) throw new KeyNotFoundException("NCR not found");

        if (ncr.Status != NcrStatus.Open)
            throw new InvalidOperationException("Can only assign an investigator when NCR is Open");

        ncr.AssignedTo = assignedTo;
        ncr.Status = NcrStatus.UnderInvestigation;
        ncr.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        await _publisher.Publish(new NcrAssigned { NcrId = ncrId, AssignedTo = assignedTo }, ct);
    }

    /// <summary>
    /// Records the root cause of an NCR, its category, and updates the NCR status.
    /// </summary>
    public async Task RecordRootCauseAsync(Guid ncrId, string rootCause, RootCauseCategory category, CancellationToken ct = default)
    {
        var ncr = await _db.NonConformanceReports.FindAsync(new object[] { ncrId }, ct);
        if (ncr == null) throw new KeyNotFoundException("NCR not found");

        if (ncr.Status != NcrStatus.UnderInvestigation)
            throw new InvalidOperationException("Root cause can only be recorded when NCR is UnderInvestigation");

        ncr.RootCause = rootCause;
        ncr.RootCauseCategory = category;
        ncr.Status = NcrStatus.RootCauseIdentified;
        ncr.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        await _publisher.Publish(new RootCauseRecorded { NcrId = ncrId, RootCause = rootCause, RootCauseCategory = category }, ct);

        // Recurrence detection: count NCRs with same category in last 30 days
        var since = DateTime.UtcNow.AddDays(-30);
        var count = await _db.NonConformanceReports
            .Where(x => x.RootCauseCategory == category && x.CreatedAt >= since)
            .CountAsync(ct);

        if (count >= RecurrenceThreshold)
        {
            var ncrIds = await _db.NonConformanceReports
                .Where(x => x.RootCauseCategory == category && x.CreatedAt >= since)
                .Select(x => x.Id)
                .ToArrayAsync(ct);

            var affectedProducts = await _db.NonConformanceReports
                .Where(x => x.RootCauseCategory == category && x.CreatedAt >= since)
                .Select(x => x.ProductId)
                .Distinct()
                .ToArrayAsync(ct);

            await _publisher.Publish(new SystemicIssueDetected
            {
                RootCauseCategory = category,
                AffectedProductIds = affectedProducts,
                NcrIds = ncrIds,
                OccurrenceCount = count
            }, ct);
        }
    }

    /// <summary>
    /// Decides the disposition of an NCR and updates its status accordingly.
    /// </summary>
    public async Task DecideDispositionAsync(Guid ncrId, Disposition disposition, CancellationToken ct = default)
    {
        var ncr = await _db.NonConformanceReports.FindAsync(new object[] { ncrId }, ct);
        if (ncr == null) throw new KeyNotFoundException("NCR not found");

        if (ncr.Status != NcrStatus.RootCauseIdentified && ncr.Status != NcrStatus.UnderInvestigation)
            throw new InvalidOperationException("Disposition can only be decided after root cause identification or investigation");

        ncr.Disposition = disposition;
        ncr.Status = NcrStatus.DispositionDecided;
        ncr.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        await _publisher.Publish(new DispositionDecided { NcrId = ncrId, Disposition = disposition }, ct);

        if (disposition == Disposition.UseAsIs)
        {
            // move to awaiting approval automatically and request approval event
            ncr.Status = NcrStatus.AwaitingApproval;
            ncr.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            await _publisher.Publish(new ApprovalRequested { NcrId = ncrId, Disposition = disposition }, ct);
        }

        if (disposition == Disposition.Scrap)
        {
            // publish product scraped event so ProductService can handle scrap lifecycle
            await _publisher.Publish(new ProductScraped { ProductId = ncr.ProductId, NcrId = ncrId }, ct);
        }
    }

    /// <summary>
    /// Approves the disposition of an NCR, setting its status to Approved.
    /// </summary>
    public async Task ApproveDispositionAsync(Guid ncrId, string approvedBy, CancellationToken ct = default)
    {
        var ncr = await _db.NonConformanceReports.FindAsync(new object[] { ncrId }, ct);
        if (ncr == null) throw new KeyNotFoundException("NCR not found");

        if (ncr.Status != NcrStatus.AwaitingApproval) throw new InvalidOperationException("No disposition awaiting approval");
        if (ncr.Disposition != Disposition.UseAsIs) throw new InvalidOperationException("Only UseAsIs dispositions require approval");

        ncr.DispositionApprovedBy = approvedBy;
        ncr.DispositionApprovedAt = DateTime.UtcNow;
        // set to Approved so the NCR is in a closeable/approved state
        ncr.Status = NcrStatus.Approved;
        ncr.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        await _publisher.Publish(new DispositionApproved { NcrId = ncrId, ApprovedBy = approvedBy }, ct);
    }

    /// <summary>
    /// Adds a corrective action to an NCR and updates the NCR status to ActionRequired.
    /// </summary>
    public async Task<Guid> AddCorrectiveActionAsync(Guid ncrId, string description, CorrectiveActionType type, string assignedTo, DateTime? dueDate, CancellationToken ct = default)
    {
        var ncr = await _db.NonConformanceReports.FindAsync(new object[] { ncrId }, ct);
        if (ncr == null) throw new KeyNotFoundException("NCR not found");

        if (ncr.Status != NcrStatus.DispositionDecided && ncr.Status != NcrStatus.ActionRequired && ncr.Status != NcrStatus.RootCauseIdentified)
            throw new InvalidOperationException("Cannot add corrective actions in the current state");

        var action = new CorrectiveAction
        {
            Id = Guid.NewGuid(),
            NcrId = ncrId,
            Description = description,
            Type = type,
            Status = CorrectiveActionStatus.Defined,
            AssignedTo = assignedTo,
            DueDate = dueDate,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.CorrectiveActions.Add(action);
        await _db.SaveChangesAsync(ct);

        await _publisher.Publish(new CorrectiveActionDefined
        {
            NcrId = ncrId,
            ActionId = action.Id,
            Description = description,
            Type = type,
            AssignedTo = assignedTo
        }, ct);

        // set NCR status to action required
        ncr.Status = NcrStatus.ActionRequired;
        ncr.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return action.Id;
    }

    /// <summary>
    /// Marks a corrective action as implemented and publishes an event.
    /// If the NCR disposition is Rework, schedules a re-inspection.
    /// </summary>
    public async Task ImplementCorrectiveActionAsync(Guid ncrId, Guid actionId, CancellationToken ct = default)
    {
        var action = await _db.CorrectiveActions.FirstOrDefaultAsync(x => x.Id == actionId && x.NcrId == ncrId, ct);
        if (action == null) throw new KeyNotFoundException("Corrective action not found");

        if (action.Status == CorrectiveActionStatus.Implemented)
            throw new InvalidOperationException("Corrective action already implemented");

        action.Status = CorrectiveActionStatus.Implemented;
        action.CompletedAt = DateTime.UtcNow;
        action.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        await _publisher.Publish(new CorrectiveActionImplemented { NcrId = ncrId, ActionId = actionId });

        // if disposition is Rework, schedule re-inspection
        var ncr = await _db.NonConformanceReports.FindAsync(new object[] { ncrId }, ct);
        if (ncr != null && ncr.Disposition == Disposition.Rework)
        {
            await _publisher.Publish(new ReInspectionScheduled { NcrId = ncrId, ProductId = ncr.ProductId, Reason = "Rework completed" });
            ncr.Status = NcrStatus.VerificationRequired;
            ncr.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
    }

    // New: Start corrective action (transition to InProgress)
    /// <summary>
    /// Starts a corrective action, transitioning its status to InProgress.
    /// </summary>
    public async Task StartCorrectiveActionAsync(Guid ncrId, Guid actionId, string startedBy, CancellationToken ct = default)
    {
        var action = await _db.CorrectiveActions.FirstOrDefaultAsync(x => x.Id == actionId && x.NcrId == ncrId, ct);
        if (action == null) throw new KeyNotFoundException("Corrective action not found");

        if (action.Status != CorrectiveActionStatus.Defined)
            throw new InvalidOperationException("Can only start corrective actions that are in Defined state");

        action.Status = CorrectiveActionStatus.InProgress;
        action.UpdatedAt = DateTime.UtcNow;

        // update parent NCR status if appropriate
        var ncr = await _db.NonConformanceReports.FindAsync(new object[] { ncrId }, ct);
        if (ncr != null && ncr.Status == NcrStatus.ActionRequired)
        {
            ncr.Status = NcrStatus.ActionInProgress;
            ncr.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(ct);

        await _publisher.Publish(new CorrectiveActionStarted { NcrId = ncrId, ActionId = actionId, StartedBy = startedBy });
    }

    /// <summary>
    /// Requests verification for an NCR, scheduling a re-inspection.
    /// </summary>
    public async Task RequestVerificationAsync(Guid ncrId, string reason, CancellationToken ct = default)
    {
        var ncr = await _db.NonConformanceReports.FindAsync(new object[] { ncrId }, ct);
        if (ncr == null) throw new KeyNotFoundException("NCR not found");

        if (ncr.Disposition == null) throw new InvalidOperationException("Cannot request verification without disposition");

        await _publisher.Publish(new ReInspectionScheduled { NcrId = ncrId, ProductId = ncr.ProductId, Reason = reason }, ct);
        ncr.Status = NcrStatus.VerificationRequired;
        ncr.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Closes an NCR, ensuring the disposition matches and any required verifications are complete.
    /// </summary>
    public async Task CloseAsync(Guid ncrId, Disposition disposition, string closedBy, CancellationToken ct = default)
    {
        var ncr = await _db.NonConformanceReports.FindAsync(new object[] { ncrId }, ct);
        if (ncr == null) throw new KeyNotFoundException("NCR not found");

        if (ncr.Disposition == null) throw new InvalidOperationException("Cannot close NCR without disposition");

        // ensure passed disposition matches stored disposition to avoid accidental mismatches
        if (ncr.Disposition != disposition) throw new InvalidOperationException("Disposition mismatch on close request");

        // If disposition requires verification (Rework), ensure status is VerificationRequired or Approved (if no verification)
        if (ncr.Disposition == Disposition.Rework && ncr.Status != NcrStatus.VerificationRequired && ncr.Status != NcrStatus.Approved && ncr.Status != NcrStatus.DispositionDecided)
        {
            throw new InvalidOperationException("Rework requires verification before closing");
        }

        ncr.Status = NcrStatus.Closed;
        ncr.ClosedAt = DateTime.UtcNow;
        ncr.ClosedBy = closedBy;
        ncr.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        var resolutionTime = ncr.ClosedAt!.Value - ncr.CreatedAt;
        await _publisher.Publish(new NcrClosed { NcrId = ncrId, Disposition = disposition, ResolutionTime = resolutionTime, ClosedBy = closedBy }, ct);
    }

    /// <summary>
    /// Creates a new NCR for a given inspection and product, initializing its status to Open.
    /// </summary>
    public async Task<Guid> CreateAsync(Guid inspectionId, Guid productId, string? notes = null, CancellationToken ct = default)
    {
        var ncr = new NonConformanceReport
        {
            Id = Guid.NewGuid(),
            InspectionId = inspectionId,
            ProductId = productId,
            Status = NcrStatus.Open,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Notes = notes
        };

        _db.NonConformanceReports.Add(ncr);
        await _db.SaveChangesAsync(ct);

        await _publisher.Publish(new NcrCreated { NcrId = ncr.Id, InspectionId = inspectionId, ProductId = productId }, ct);

        return ncr.Id;
    }

    /// <summary>
    /// Retrieves systemic issues detected from NCRs based on recurrence of root cause categories.
    /// </summary>
    public async Task<IEnumerable<SystemicIssue>> GetSystemicIssuesAsync(CancellationToken ct = default)
    {
        var since = DateTime.UtcNow.AddDays(-30);

        var groups = await _db.NonConformanceReports
            .Where(x => x.RootCauseCategory != null && x.CreatedAt >= since)
            .GroupBy(x => x.RootCauseCategory)
            .Select(g => new
            {
                Category = g.Key!.Value,
                Count = g.Count(),
                NcrIds = g.Select(x => x.Id).ToArray(),
                ProductIds = g.Select(x => x.ProductId).Distinct().ToArray()
            })
            .Where(x => x.Count >= RecurrenceThreshold)
            .ToListAsync(ct);

        return groups.Select(g => new SystemicIssue(
            g.Category,
            g.ProductIds,
            g.NcrIds,
            g.Count
        )).ToList();
    }

    /// <summary>
    /// Retrieves all corrective actions associated with an NCR.
    /// </summary>
    public async Task<IEnumerable<CorrectiveAction>> GetCorrectiveActionsAsync(Guid ncrId, CancellationToken ct = default)
    {
        return await _db.CorrectiveActions
            .Where(a => a.NcrId == ncrId)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Updates the details of a corrective action.
    /// </summary>
    public async Task UpdateCorrectiveActionAsync(Guid ncrId, Guid actionId, string? description, string? assignedTo, DateTime? dueDate, CancellationToken ct = default)
    {
        var action = await _db.CorrectiveActions.FirstOrDefaultAsync(x => x.Id == actionId && x.NcrId == ncrId, ct);
        if (action == null) throw new KeyNotFoundException("Corrective action not found");

        if (!string.IsNullOrWhiteSpace(description)) action.Description = description;
        if (!string.IsNullOrWhiteSpace(assignedTo)) action.AssignedTo = assignedTo;
        action.DueDate = dueDate;
        action.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
    }
}