using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Request to add a corrective action to an NCR.</summary>
public record CorrectiveActionRequest(string Description, CorrectiveActionType Type, string AssignedTo, DateTime? DueDate);

/// <summary>Request to update a corrective action.</summary>
public record UpdateCorrectiveActionRequest(string? Description, string? AssignedTo, DateTime? DueDate);

/// <summary>Request to start work on a corrective action.</summary>
public record StartCorrectiveActionRequest(string StartedBy);
