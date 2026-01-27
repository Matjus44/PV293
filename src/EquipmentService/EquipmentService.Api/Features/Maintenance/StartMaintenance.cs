using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Domain.Entities;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Maintenance;

public static class StartMaintenance
{
    public record Request(
        MaintenanceType Type,
        string PerformedBy,
        string Description,
        string? Notes
    );

    public record Response(
        Guid Id,
        Guid EquipmentId,
        MaintenanceType Type,
        DateTime StartedAt,
        string PerformedBy,
        string Description,
        string? Notes,
        DateTime CreatedAt
    );

    public class Endpoint : ControllerBase
    {
        [HttpPost("/api/equipment/{equipmentId:guid}/maintenance/start")]
        public static async Task<IResult> Handle(
            Guid equipmentId,
            [FromBody] Request request,
            EquipmentDbContext context,
            IPublishEndpoint publishEndpoint,
            ILogger<Endpoint> logger)
        {
            var equipment = await context.Equipment
                .Include(e => e.MaintenanceEvents)
                .FirstOrDefaultAsync(e => e.Id == equipmentId && !e.IsDecommissioned);

            if (equipment == null)
            {
                return Results.NotFound(new { message = $"Equipment with ID {equipmentId} not found." });
            }

            // check if theres already an active maintenance event
            var hasActiveMaintenance = equipment.MaintenanceEvents.Any(m => m.IsInProgress);
            if (hasActiveMaintenance)
            {
                return Results.Conflict(new { message = $"Equipment {equipment.Identifier} already has an active maintenance event." });
            }

            var maintenanceEvent = new MaintenanceEvent
            {
                Id = Guid.NewGuid(),
                EquipmentId = equipmentId,
                Type = request.Type,
                StartedAt = DateTime.UtcNow,
                PerformedBy = request.PerformedBy,
                Description = request.Description,
                Notes = request.Notes,
                CreatedAt = DateTime.UtcNow
            };

            context.MaintenanceEvents.Add(maintenanceEvent);

            equipment.StartMaintenance();

            await context.SaveChangesAsync();

            logger.LogInformation(
                "Started {Type} maintenance for equipment {Identifier}",
                request.Type, equipment.Identifier);

            await publishEndpoint.Publish(new MaintenanceStarted
            {
                EquipmentId = equipment.Id,
                MaintenanceEventId = maintenanceEvent.Id,
                MaintenanceType = maintenanceEvent.Type,
                PerformedBy = maintenanceEvent.PerformedBy
            });

            await publishEndpoint.Publish(new EquipmentStatusChanged
            {
                EquipmentId = equipment.Id,
                Identifier = equipment.Identifier,
                Status = equipment.Status,
                CalibrationValidUntil = equipment.CalibrationValidUntil
            });

            var response = new Response(
                maintenanceEvent.Id,
                maintenanceEvent.EquipmentId,
                maintenanceEvent.Type,
                maintenanceEvent.StartedAt,
                maintenanceEvent.PerformedBy,
                maintenanceEvent.Description,
                maintenanceEvent.Notes,
                maintenanceEvent.CreatedAt
            );

            return Results.Created($"/api/equipment/{equipmentId}", response);
        }
    }
}