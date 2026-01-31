using NonConformanceService.Api.Application.DTOs;
using NonConformanceService.Api.Domain.Entities;

namespace NonConformanceService.Api.Application.Abstractions;

public interface INcrService
{
    Task<IEnumerable<NonConformanceReport>> GetAllAsync(CancellationToken ct = default);
    Task<NonConformanceReport?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<NonConformanceReport>> GetOpenAsync(CancellationToken ct = default);

    Task AssignAsync(Guid ncrId, string assignedTo, CancellationToken ct = default);
    Task RecordRootCauseAsync(Guid ncrId, string rootCause, Shared.Contracts.Enums.RootCauseCategory category, CancellationToken ct = default);
    Task DecideDispositionAsync(Guid ncrId, Shared.Contracts.Enums.Disposition disposition, CancellationToken ct = default);
    Task ApproveDispositionAsync(Guid ncrId, string approvedBy, CancellationToken ct = default);

    Task<Guid> AddCorrectiveActionAsync(Guid ncrId, string description, Shared.Contracts.Enums.CorrectiveActionType type, string assignedTo, DateTime? dueDate, CancellationToken ct = default);
    Task ImplementCorrectiveActionAsync(Guid ncrId, Guid actionId, CancellationToken ct = default);
    Task StartCorrectiveActionAsync(Guid ncrId, Guid actionId, string startedBy, CancellationToken ct = default);
    Task<IEnumerable<CorrectiveAction>> GetCorrectiveActionsAsync(Guid ncrId, CancellationToken ct = default);
    Task UpdateCorrectiveActionAsync(Guid ncrId, Guid actionId, string? description, string? assignedTo, DateTime? dueDate, CancellationToken ct = default);

    Task RequestVerificationAsync(Guid ncrId, string reason, CancellationToken ct = default);
    Task CloseAsync(Guid ncrId, Shared.Contracts.Enums.Disposition disposition, string closedBy, CancellationToken ct = default);
    Task<Guid> CreateAsync(Guid inspectionId, Guid productId, string? notes = null, CancellationToken ct = default);
    Task<IEnumerable<SystemicIssue>> GetSystemicIssuesAsync(CancellationToken ct = default);
}
