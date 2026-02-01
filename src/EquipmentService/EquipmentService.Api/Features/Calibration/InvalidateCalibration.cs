using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Calibration;

public class InvalidateCalibrationEndpoint
{
    public static async Task<IResult> Handle(
        Guid equipmentId,
        [FromBody] InvalidateCalibrationRequest request,
        EquipmentDbContext context,
        IPublishEndpoint publishEndpoint,
        ILogger<InvalidateCalibrationEndpoint> logger)
    {
        var equipment = await context.Equipment
            .FirstOrDefaultAsync(e => e.Id == equipmentId && !e.IsDecommissioned);

        if (equipment == null)
        {
            return Results.NotFound(new { message = $"Equipment with ID {equipmentId} not found." });
        }

        // check if calibration is already invalid/expired
        if (equipment.CalibrationValidUntil == null)
        {
            return Results.Conflict(new { message = $"Equipment {equipment.Identifier} has no calibration to invalidate." });
        }

        // invalidate calibration by setting validity to now (expired)
        var previousValidUntil = equipment.CalibrationValidUntil;
        equipment.CalibrationValidUntil = DateTime.UtcNow;
        equipment.UpdatedAt = DateTime.UtcNow;

        // set status to Offline since calibration is now invalid
        equipment.Status = EquipmentStatus.Offline;

        await context.SaveChangesAsync();

        logger.LogInformation(
            "Calibration invalidated for equipment {Identifier}. Reason: {Reason}. Previous valid until: {PreviousValidUntil}",
            equipment.Identifier, request.Reason, previousValidUntil);

        await publishEndpoint.Publish(new CalibrationInvalidated
        {
            EquipmentId = equipment.Id,
            Reason = request.Reason,
            InvalidatedBy = request.InvalidatedBy
        });

        return Results.Ok(new InvalidateCalibrationResponse(
            equipment.Id,
            equipment.Identifier,
            request.Reason,
            request.InvalidatedBy,
            DateTime.UtcNow
        ));
    }
}
