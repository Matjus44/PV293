using NonConformanceService.Api.Domain.Abstractions;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Endpoint for deciding the disposition of an NCR.</summary>
public static class DecideDisposition
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, DispositionRequest req) =>
        {
            await svc.DecideDispositionAsync(id, req.Disposition);
            return Results.NoContent();
        };
    }
}

/// <summary>Endpoint for approving a UseAsIs disposition.</summary>
public static class ApproveDisposition
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, ApproveRequest req) =>
        {
            await svc.ApproveDispositionAsync(id, req.ApprovedBy);
            return Results.NoContent();
        };
    }
}
