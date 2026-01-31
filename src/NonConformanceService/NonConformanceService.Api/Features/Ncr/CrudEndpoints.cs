using NonConformanceService.Api.Application.Abstractions;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Request to create a new NCR.</summary>
public record CreateNcrRequest(Guid InspectionId, Guid ProductId, string? Notes);

/// <summary>Endpoint for creating a new NCR.</summary>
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

/// <summary>Endpoint for retrieving all NCRs.</summary>
public static class GetNcrs
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc) => Results.Ok(await svc.GetAllAsync());
    }
}

/// <summary>Endpoint for retrieving all open NCRs.</summary>
public static class GetOpenNcrs
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc) => Results.Ok(await svc.GetOpenAsync());
    }
}

/// <summary>Endpoint for retrieving a specific NCR by ID.</summary>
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
