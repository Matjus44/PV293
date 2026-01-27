using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Equipment;

public static class MarkAsOperational
{
    public class Endpoint : ControllerBase
    {
        [HttpPost("/api/equipment/{id:guid}/mark-operational")]
        public static async Task<IResult> Handle(
            Guid id,
            EquipmentDbContext context,
            IPublishEndpoint publishEndpoint,
            ILogger<Endpoint> logger)
        {
            var equipment = await context.Equipment
                .FirstOrDefaultAsync(e => e.Id == id && !e.IsDecommissioned);

            if (equipment == null)
            {
                return Results.NotFound(new { message = $"Equipment with ID {id} not found." });
            }

            // validate that calibration is still valid
            if (equipment.IsCalibrationExpired())
            {
                return Results.BadRequest(new { message = $"Cannot mark equipment {equipment.Identifier} as operational: calibration has expired." });
            }

            equipment.MarkAsOperational();
            await context.SaveChangesAsync();

            logger.LogInformation("Marked equipment {Identifier} as operational", equipment.Identifier);

            await publishEndpoint.Publish(new EquipmentOperational
            {
                EquipmentId = equipment.Id
            });

            await publishEndpoint.Publish(new EquipmentStatusChanged
            {
                EquipmentId = equipment.Id,
                Identifier = equipment.Identifier,
                Status = equipment.Status,
                CalibrationValidUntil = equipment.CalibrationValidUntil
            });

            return Results.Ok(new { message = "Equipment marked as operational." });
        }
    }
}