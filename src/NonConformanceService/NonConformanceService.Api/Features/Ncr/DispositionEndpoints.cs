using NonConformanceService.Api.Application.Abstractions;
using Microsoft.AspNetCore.Http;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Ncr;

public record DispositionRequest(Disposition Disposition);
public record ApproveRequest(string ApprovedBy);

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

