using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Policies;

public class ResolutionPolicy : IConsumer<EquipmentInspected>
{
    private readonly EquipmentDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<ResolutionPolicy> _logger;

    public ResolutionPolicy(
        EquipmentDbContext context,
        IPublishEndpoint publishEndpoint,
        ILogger<ResolutionPolicy> logger)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<EquipmentInspected> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "ResolutionPolicy: Processing inspection result for equipment {EquipmentId}. Result: {Result}",
            message.EquipmentId, message.InspectionResult);

        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == message.EquipmentId && !e.IsDecommissioned);

        if (equipment == null)
        {
            _logger.LogWarning(
                "ResolutionPolicy: Equipment {EquipmentId} not found",
                message.EquipmentId);
            return;
        }

        switch (message.InspectionResult)
        {
            case "NeedsMaintenance":
                await HandleNeedsMaintenance(equipment, message);
                break;

            case "NeedsCalibration":
                await HandleNeedsCalibration(equipment, message);
                break;

            case "Operational":
                await HandleOperational(equipment, message);
                break;

            case "NeedsReplacement":
                await HandleNeedsReplacement(equipment, message);
                break;

            default:
                _logger.LogWarning(
                    "ResolutionPolicy: Unknown inspection result '{Result}' for equipment {EquipmentId}",
                    message.InspectionResult, message.EquipmentId);
                break;
        }
    }

    private async Task HandleNeedsMaintenance(Domain.Entities.Equipment equipment, EquipmentInspected message)
    {
        _logger.LogInformation(
            "ResolutionPolicy: Equipment {Identifier} needs maintenance. Flagging for maintenance.",
            equipment.Identifier);

        equipment.Flag();
        equipment.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _publishEndpoint.Publish(new EquipmentFlagged
        {
            EquipmentId = equipment.Id,
            Reason = $"Maintenance required per preliminary inspection by {message.InspectedBy}. Notes: {message.Notes ?? "N/A"}",
            ConsecutiveFailureCount = equipment.ConsecutiveFailureCount
        });
    }

    private async Task HandleNeedsCalibration(Domain.Entities.Equipment equipment, EquipmentInspected message)
    {
        _logger.LogInformation(
            "ResolutionPolicy: Equipment {Identifier} needs calibration. Invalidating current calibration.",
            equipment.Identifier);

        // invalidate calibration
        equipment.CalibrationValidUntil = DateTime.UtcNow;
        equipment.Status = EquipmentStatus.Offline;
        equipment.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _publishEndpoint.Publish(new CalibrationInvalidated
        {
            EquipmentId = equipment.Id,
            Reason = $"Calibration invalidated per preliminary inspection by {message.InspectedBy}. Notes: {message.Notes ?? "N/A"}",
            InvalidatedBy = message.InspectedBy
        });
    }

    private async Task HandleOperational(Domain.Entities.Equipment equipment, EquipmentInspected message)
    {
        _logger.LogInformation(
            "ResolutionPolicy: Equipment {Identifier} confirmed operational.",
            equipment.Identifier);

        // only update if not already operational
        if (equipment.Status != EquipmentStatus.Operational)
        {
            equipment.MarkAsOperational();
            await _context.SaveChangesAsync();

            await _publishEndpoint.Publish(new EquipmentOperational
            {
                EquipmentId = equipment.Id
            });
        }
    }

    private async Task HandleNeedsReplacement(Domain.Entities.Equipment equipment, EquipmentInspected message)
    {
        _logger.LogInformation(
            "ResolutionPolicy: Equipment {Identifier} needs replacement. Flagging for replacement.",
            equipment.Identifier);

        equipment.Flag();
        equipment.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _publishEndpoint.Publish(new EquipmentFlagged
        {
            EquipmentId = equipment.Id,
            Reason = $"Replacement required per preliminary inspection by {message.InspectedBy}. Notes: {message.Notes ?? "N/A"}",
            ConsecutiveFailureCount = equipment.ConsecutiveFailureCount
        });
    }
}