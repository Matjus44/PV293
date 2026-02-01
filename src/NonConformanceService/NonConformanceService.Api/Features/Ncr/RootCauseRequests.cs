using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Request to record root cause for an NCR.</summary>
public record RootCauseRequest(string RootCause, RootCauseCategory RootCauseCategory);
