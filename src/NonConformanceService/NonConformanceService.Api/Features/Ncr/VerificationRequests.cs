using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Request to request verification/re-inspection for an NCR.</summary>
public record RequestVerificationRequest(string Reason);

/// <summary>Request to close an NCR.</summary>
public record CloseRequest(Disposition Disposition, string ClosedBy);
