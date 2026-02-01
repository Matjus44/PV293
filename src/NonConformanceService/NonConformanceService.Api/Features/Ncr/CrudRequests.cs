namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Request to create a new NCR.</summary>
public record CreateNcrRequest(Guid InspectionId, Guid ProductId, string? Notes);
