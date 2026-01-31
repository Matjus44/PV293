using NonConformanceService.Api.Application.Abstractions;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Request to record root cause for an NCR.</summary>
public record RootCauseRequest(string RootCause, RootCauseCategory RootCauseCategory);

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
