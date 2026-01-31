using NonConformanceService.Api.Application.Abstractions;
using Microsoft.AspNetCore.Http;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Ncr;

public record RootCauseRequest(string RootCause, RootCauseCategory RootCauseCategory);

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

