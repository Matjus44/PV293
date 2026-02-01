using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Equipment;

public class RegisterEquipmentEndpoint : ControllerBase
{
    [HttpPost("/api/equipment")]
    public static async Task<IResult> Handle(
        [FromBody] RegisterEquipmentRequest request,
        EquipmentDbContext context,
        IPublishEndpoint publishEndpoint,
        ILogger<RegisterEquipmentEndpoint> logger)
    {
        // check for duplicate identifier
        var exists = await context.Equipment
            .AnyAsync(e => e.Identifier == request.Identifier);

        if (exists)
        {
            return Results.Conflict(new { message = $"Equipment with identifier '{request.Identifier}' already exists." });
        }

        var equipment = new Domain.Entities.Equipment
        {
            Id = Guid.NewGuid(),
            Identifier = request.Identifier,
            Name = request.Name,
            Type = request.Type,
            Location = request.Location,
            Status = EquipmentStatus.Operational,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.Equipment.Add(equipment);
        await context.SaveChangesAsync();

        logger.LogInformation("Registered new equipment: {Identifier} ({Id})", equipment.Identifier, equipment.Id);

        await publishEndpoint.Publish(new EquipmentRegistered
        {
            EquipmentId = equipment.Id,
            Identifier = equipment.Identifier,
            Name = equipment.Name,
            Type = equipment.Type,
            Location = equipment.Location,
            Status = equipment.Status
        });

        var response = new RegisterEquipmentResponse(
            equipment.Id,
            equipment.Identifier,
            equipment.Name,
            equipment.Type,
            equipment.Location,
            equipment.Status,
            equipment.CreatedAt
        );

        return Results.Created($"/api/equipment/{equipment.Id}", response);
    }
}
