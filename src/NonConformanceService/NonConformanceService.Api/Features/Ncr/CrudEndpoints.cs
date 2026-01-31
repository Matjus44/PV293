using NonConformanceService.Api.Application.Abstractions;
using Microsoft.AspNetCore.Http;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Ncr;

public record CreateNcrRequest(Guid InspectionId, Guid ProductId, string? Notes);

public static class CreateNcr
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, CreateNcrRequest req) =>
        {
            var id = await svc.CreateAsync(req.InspectionId, req.ProductId, req.Notes);
            return Results.Created($"/api/ncr/{id}", new { id });
        };
    }
}

public static class GetNcrs
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc) => Results.Ok(await svc.GetAllAsync());
    }
}

public static class GetOpenNcrs
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc) => Results.Ok(await svc.GetOpenAsync());
    }
}

public static class GetNcrById
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id) =>
        {
            var ncr = await svc.GetByIdAsync(id);
            return ncr is null ? Results.NotFound() : Results.Ok(ncr);
        };
    }
}
