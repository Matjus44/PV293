using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;

namespace EquipmentService.Api.Features.Equipment;

public static class GetFlaggedEquipment
{
    public record Response(
        Guid Id,
        string Identifier,
        string Name,
        EquipmentType Type,
        string? Location,
        int ConsecutiveFailureCount,
        string FlagReason,
        DateTime? CalibrationValidUntil
    );

    public class Endpoint : ControllerBase
    {
        private const int ConsecutiveFailureThreshold = 5;

        [HttpGet("/api/equipment/flagged")]
        public static async Task<IResult> Handle(EquipmentDbContext context)
        {
            var flaggedEquipment = await context.Equipment
                .Where(e => e.Status == EquipmentStatus.Flagged && !e.IsDecommissioned)
                .OrderByDescending(e => e.ConsecutiveFailureCount)
                .ToListAsync();

            var response = flaggedEquipment.Select(e => new Response(
                e.Id,
                e.Identifier,
                e.Name,
                e.Type,
                e.Location,
                e.ConsecutiveFailureCount,
                $"Exceeded {ConsecutiveFailureThreshold} consecutive inspection failures",
                e.CalibrationValidUntil
            ));

            return Results.Ok(response);
        }
    }
}