using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Request to decide the disposition for an NCR.</summary>
public record DispositionRequest(Disposition Disposition);

/// <summary>Request to approve a UseAsIs disposition.</summary>
public record ApproveRequest(string ApprovedBy);
