using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InspectionService.Api.Infrastructure;
using Shared.Contracts.Enums;

namespace InspectionService.Api.Features.Inspections;

public static class GetInspections
{
    public record InspectionSummary(
        Guid Id,
        Guid ProductId,
        Guid? EquipmentId,
        SourceType SourceType,
        InspectionStatus Status,
        DateTime CreatedAt,
        DateTime? CompletedAt
    );

    public record Response(
        List<InspectionSummary> Inspections,
        int TotalCount
    );

    public class Endpoint : ControllerBase
    {
        [HttpGet("/api/inspections")]
        public static async Task<IResult> Handle(
            [FromQuery] Guid? productId,
            [FromQuery] Guid? equipmentId,
            [FromQuery] InspectionStatus? status,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            InspectionDbContext context = null!)
        {
            var query = context.Inspections.AsQueryable();

            if (productId.HasValue)
                query = query.Where(i => i.ProductId == productId.Value);

            if (equipmentId.HasValue)
                query = query.Where(i => i.EquipmentId == equipmentId.Value);

            if (status.HasValue)
                query = query.Where(i => i.Status == status.Value);

            var totalCount = await query.CountAsync();

            var inspections = await query
                .OrderByDescending(i => i.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(i => new InspectionSummary(
                    i.Id,
                    i.ProductId,
                    i.EquipmentId,
                    i.SourceType,
                    i.Status,
                    i.CreatedAt,
                    i.CompletedAt
                ))
                .ToListAsync();

            return Results.Ok(new Response(inspections, totalCount));
        }
    }
}
