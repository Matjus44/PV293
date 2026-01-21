using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;

namespace EquipmentService.Api.Features.Equipment;

public static class GetAllEquipment
{
    public record Response(
        Guid Id,
        string Identifier,
        string Name,
        EquipmentType Type,
        string? Location,
        EquipmentStatus Status,
        int ConsecutiveFailureCount,
        DateTime? CalibrationValidUntil,
        bool IsCalibrationValid,
        DateTime CreatedAt,
        DateTime UpdatedAt
    );

    public class Endpoint : ControllerBase
    {
        [HttpGet("/api/equipment")]
        public static async Task<IResult> Handle(
            [FromQuery] bool includeDecommissioned,
            EquipmentDbContext context)
        {
            var query = context.Equipment.AsQueryable();

            if (!includeDecommissioned)
            {
                query = query.Where(e => !e.IsDecommissioned);
            }

            var equipment = await query
                .OrderBy(e => e.Identifier)
                .ToListAsync();

            var response = equipment.Select(e => new Response(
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
}