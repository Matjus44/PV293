using NonConformanceService.Api.Application.Abstractions;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Request to decide the disposition for an NCR.</summary>
public record DispositionRequest(Disposition Disposition);

/// <summary>Request to approve a UseAsIs disposition.</summary>
public record ApproveRequest(string ApprovedBy);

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
