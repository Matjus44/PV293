using NonConformanceService.Api.Domain.Abstractions;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Endpoint for requesting verification/re-inspection for an NCR.</summary>
public static class RequestVerification
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, RequestVerificationRequest req) =>
        {
            await svc.RequestVerificationAsync(id, req.Reason);
            return Results.NoContent();
        };
    }
}

/// <summary>Endpoint for closing an NCR.</summary>
public static class CloseNcr
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, CloseRequest req) =>
        {
            await svc.CloseAsync(id, req.Disposition, req.ClosedBy);
            return Results.NoContent();
        };
    }
}

/// <summary>Endpoint for retrieving detected systemic issues.</summary>
public static class GetSystemicIssues
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc) => Results.Ok(await svc.GetSystemicIssuesAsync());
    }
}
