using NonConformanceService.Api.Application.Abstractions;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Request to assign an investigator to an NCR.</summary>
public record AssignNcrRequest(string AssignedTo);

/// <summary>Endpoint for assigning an investigator to an NCR.</summary>
public static class AssignNcr
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, AssignNcrRequest req) =>
        {
            await svc.AssignAsync(id, req.AssignedTo);
            return Results.NoContent();
        };
    }
}
