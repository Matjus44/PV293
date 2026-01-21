using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Maintenance;

public static class CompleteMaintenance
{
    public record Request(
        string? Notes,
        bool MarkAsOperational = true
    );

    public record Response(
        Guid Id,
        Guid EquipmentId,
        MaintenanceType Type,
        DateTime StartedAt,
        DateTime? CompletedAt,
        string PerformedBy,
        string Description,
        string? Notes,
        DateTime CreatedAt
    );

    public class Endpoint : ControllerBase
    {
        [HttpPost("/api/equipment/{equipmentId:guid}/maintenance/complete")]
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

            // find the active maintenance event
            var activeMaintenanceEvent = equipment.MaintenanceEvents.FirstOrDefault(m => m.IsInProgress);
            if (activeMaintenanceEvent == null)
            {
                return Results.Conflict(new { message = $"Equipment {equipment.Identifier} has no active maintenance event to complete." });
            }

            activeMaintenanceEvent.Complete(request.Notes);

            if (request.MarkAsOperational)
            {
                equipment.MarkAsOperational();
            }

            await context.SaveChangesAsync();

            logger.LogInformation(
                "Completed maintenance for equipment {Identifier}, marked operational: {MarkAsOperational}",
                equipment.Identifier, request.MarkAsOperational);

            await publishEndpoint.Publish(new MaintenanceCompleted
            {
                EquipmentId = equipment.Id,
                MaintenanceEventId = activeMaintenanceEvent.Id
            });

            if (request.MarkAsOperational)
            {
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
            }

            var response = new Response(
                activeMaintenanceEvent.Id,
                activeMaintenanceEvent.EquipmentId,
                activeMaintenanceEvent.Type,
                activeMaintenanceEvent.StartedAt,
                activeMaintenanceEvent.CompletedAt,
                activeMaintenanceEvent.PerformedBy,
                activeMaintenanceEvent.Description,
                activeMaintenanceEvent.Notes,
                activeMaintenanceEvent.CreatedAt
            );

            return Results.Ok(response);
        }
    }
}