using NonConformanceService.Api.Domain.Abstractions;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Endpoint for recording the root cause of an NCR.</summary>
public static class RootCause
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, RootCauseRequest req) =>
        {
            await svc.RecordRootCauseAsync(id, req.RootCause, req.RootCauseCategory);
            return Results.NoContent();
        };
    }
}
