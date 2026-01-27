using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Equipment;

public static class DecommissionEquipment
{
    public class Endpoint : ControllerBase
    {
        [HttpDelete("/api/equipment/{id:guid}")]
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

            equipment.Decommission();
            await context.SaveChangesAsync();

            logger.LogInformation("Decommissioned equipment: {Identifier} ({Id})", equipment.Identifier, equipment.Id);

            await publishEndpoint.Publish(new EquipmentDecommissioned
            {
                EquipmentId = equipment.Id
            });

            return Results.NoContent();
        }
    }
}