using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EquipmentService.Api.Infrastructure;

namespace EquipmentService.Api.Features.Equipment;

public class GetAllEquipmentEndpoint : ControllerBase
{
    [HttpGet("/api/equipment")]
    public static async Task<IResult> Handle(
        EquipmentDbContext context,
        [FromQuery] bool includeDecommissioned = false)
    {
        var query = context.Equipment.AsQueryable();

        if (!includeDecommissioned)
        {
            query = query.Where(e => !e.IsDecommissioned);
        }

        var equipment = await query
            .OrderBy(e => e.Identifier)
            .ToListAsync();

        var response = equipment.Select(e => new GetAllEquipmentResponse(
            e.Id,
            e.Identifier,
            e.Name,
            e.Type,
            e.Location,
            e.Status,
            e.ConsecutiveFailureCount,
            e.CalibrationValidUntil,
            e.CalibrationValidUntil.HasValue && e.CalibrationValidUntil.Value > DateTime.UtcNow,
            e.CreatedAt,
            e.UpdatedAt
        ));

        return Results.Ok(response);
    }
}
