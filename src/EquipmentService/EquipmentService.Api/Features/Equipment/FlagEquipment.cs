using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Equipment;

public class FlagEquipmentEndpoint
{
    public static async Task<IResult> Handle(
        Guid id,
        [FromBody] FlagEquipmentRequest request,
        EquipmentDbContext context,
        IPublishEndpoint publishEndpoint,
        ILogger<FlagEquipmentEndpoint> logger)
    {
        var equipment = await context.Equipment
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDecommissioned);

        if (equipment == null)
        {
            return Results.NotFound(new { message = $"Equipment with ID {id} not found." });
        }

        if (equipment.Status == Shared.Contracts.Enums.EquipmentStatus.Flagged)
        {
            return Results.Conflict(new { message = $"Equipment {equipment.Identifier} is already flagged." });
        }

        equipment.Flag();
        await context.SaveChangesAsync();

        logger.LogInformation(
            "Equipment {Identifier} flagged. Reason: {Reason}",
            equipment.Identifier, request.Reason);

        await publishEndpoint.Publish(new EquipmentFlagged
        {
            EquipmentId = equipment.Id,
            Reason = request.Reason,
            ConsecutiveFailureCount = equipment.ConsecutiveFailureCount
        });


        return Results.Ok(new FlagEquipmentResponse(
            equipment.Id,
            equipment.Identifier,
            equipment.Status.ToString(),
            request.Reason,
            DateTime.UtcNow
        ));
    }
}
