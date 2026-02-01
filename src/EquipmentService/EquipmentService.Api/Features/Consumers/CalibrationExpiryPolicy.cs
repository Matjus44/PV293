using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Consumers;

public class CalibrationExpiryPolicy : IConsumer<CalibrationExpired>, IConsumer<CalibrationInvalidated>
{
    private readonly EquipmentDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<CalibrationExpiryPolicy> _logger;

    public CalibrationExpiryPolicy(
        EquipmentDbContext context,
        IPublishEndpoint publishEndpoint,
        ILogger<CalibrationExpiryPolicy> logger)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CalibrationExpired> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "CalibrationExpiryPolicy: Processing expired calibration for equipment {EquipmentId}",
            message.EquipmentId);

        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == message.EquipmentId && !e.IsDecommissioned);

        if (equipment == null)
        {
            _logger.LogWarning(
                "CalibrationExpiryPolicy: Equipment {EquipmentId} not found",
                message.EquipmentId);
            return;
        }

        await _publishEndpoint.Publish(new CalibrationInvalidated
        {
            EquipmentId = equipment.Id,
            Reason = "Calibration validity period expired",
            InvalidatedBy = "System (CalibrationExpiryPolicy)"
        });
    }

    public async Task Consume(ConsumeContext<CalibrationInvalidated> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "CalibrationExpiryPolicy: Calibration invalidated for equipment {EquipmentId}, flagging equipment",
            message.EquipmentId);

        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == message.EquipmentId && !e.IsDecommissioned);

        if (equipment == null)
        {
            _logger.LogWarning(
                "CalibrationExpiryPolicy: Equipment {EquipmentId} not found",
                message.EquipmentId);
            return;
        }

        // skip if already flagged
        if (equipment.Status == Shared.Contracts.Enums.EquipmentStatus.Flagged)
        {
            _logger.LogInformation(
                "CalibrationExpiryPolicy: Equipment {Identifier} already flagged, skipping",
                equipment.Identifier);
            return;
        }

        // flag the equipment
        equipment.Flag();
        equipment.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _publishEndpoint.Publish(new EquipmentFlagged
        {
            EquipmentId = equipment.Id,
            Reason = message.Reason,
            ConsecutiveFailureCount = equipment.ConsecutiveFailureCount
        });
    }
}