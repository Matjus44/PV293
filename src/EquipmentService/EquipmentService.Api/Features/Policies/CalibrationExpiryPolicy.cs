using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Policies;

public class CalibrationExpiryPolicy : IConsumer<CalibrationExpired>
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

        // skip if already offline or flagged
        if (equipment.Status == EquipmentStatus.Offline || equipment.Status == EquipmentStatus.Flagged)
        {
            _logger.LogInformation(
                "CalibrationExpiryPolicy: Equipment {Identifier} already {Status}, skipping",
                equipment.Identifier, equipment.Status);
            return;
        }

        // set equipment to offline due to expired calibration
        equipment.Status = EquipmentStatus.Offline;
        equipment.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogWarning(
            "CalibrationExpiryPolicy: Equipment {Identifier} set to Offline due to expired calibration",
            equipment.Identifier);

        await _publishEndpoint.Publish(new CalibrationInvalidated
        {
            EquipmentId = equipment.Id,
            Reason = "Calibration validity period expired",
            InvalidatedBy = "System (CalibrationExpiryPolicy)"
        });
    }
}