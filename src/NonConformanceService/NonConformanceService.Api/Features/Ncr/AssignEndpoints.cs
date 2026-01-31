using NonConformanceService.Api.Application.Abstractions;

namespace NonConformanceService.Api.Features.Ncr;

public record AssignNcrRequest(string AssignedTo);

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
