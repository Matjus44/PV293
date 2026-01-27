using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Equipment;

public static class UpdateEquipment
{
    public record Request(
        string Identifier,
        string Name,
        string? Location
    );

    public record Response(
        Guid Id,
        string Identifier,
        string Name,
        EquipmentType Type,
        string? Location,
        EquipmentStatus Status,
        DateTime UpdatedAt
    );

    public class Endpoint : ControllerBase
    {
        [HttpPut("/api/equipment/{id:guid}")]
        public static async Task<IResult> Handle(
            Guid id,
            [FromBody] Request request,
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

            // check for duplicate identifier (if changed)
            if (equipment.Identifier != request.Identifier)
            {
                var exists = await context.Equipment
                    .AnyAsync(e => e.Identifier == request.Identifier && e.Id != id);

                if (exists)
                {
                    return Results.Conflict(new { message = $"Equipment with identifier '{request.Identifier}' already exists." });
                }
            }

            equipment.Identifier = request.Identifier;
            equipment.Name = request.Name;
            equipment.Location = request.Location;
            equipment.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync();

            logger.LogInformation("Updated equipment: {Identifier} ({Id})", equipment.Identifier, equipment.Id);

            await publishEndpoint.Publish(new EquipmentUpdated
            {
                EquipmentId = equipment.Id,
                Identifier = equipment.Identifier,
                Name = equipment.Name,
                Location = equipment.Location
            });

            var response = new Response(
                equipment.Id,
                equipment.Identifier,
                equipment.Name,
                equipment.Type,
                equipment.Location,
                equipment.Status,
                equipment.UpdatedAt
            );

            return Results.Ok(response);
        }
    }
}