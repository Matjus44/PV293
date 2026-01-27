using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Inspections;

public class HandleInspectionCompleted : IConsumer<InspectionCompleted>
{
    private readonly EquipmentDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<HandleInspectionCompleted> _logger;
    private const int ConsecutiveFailureThreshold = 5;

    public HandleInspectionCompleted(
        EquipmentDbContext context,
        IPublishEndpoint publishEndpoint,
        ILogger<HandleInspectionCompleted> logger)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<InspectionCompleted> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received InspectionCompleted event: InspectionId={InspectionId}, EquipmentId={EquipmentId}, Status={Status}",
            message.InspectionId, message.EquipmentId, message.Status);

        // only process if there is an equipment ID
        if (message.EquipmentId == null)
        {
            _logger.LogDebug("Skipping manual inspection (no equipment ID)");
            return;
        }

        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == message.EquipmentId && !e.IsDecommissioned);

        if (equipment == null)
        {
            _logger.LogWarning("Received inspection result for unknown equipment: {EquipmentId}", message.EquipmentId);
            return;
        }

        // determine if inspection passed based on status
        bool passed = message.Status == InspectionStatus.Passed;

        var shouldFlag = equipment.RecordInspectionResult(passed, ConsecutiveFailureThreshold);

        if (shouldFlag && equipment.Status != EquipmentStatus.Flagged)
        {
            equipment.Flag();

            _logger.LogWarning(
                "Equipment {Identifier} flagged due to {Count} consecutive failures",
                equipment.Identifier, equipment.ConsecutiveFailureCount);

            await _publishEndpoint.Publish(new EquipmentFlagged
            {
                EquipmentId = equipment.Id,
                Reason = $"Exceeded {ConsecutiveFailureThreshold} consecutive inspection failures",
                ConsecutiveFailureCount = equipment.ConsecutiveFailureCount
            });

            await _publishEndpoint.Publish(new EquipmentStatusChanged
            {
                EquipmentId = equipment.Id,
                Identifier = equipment.Identifier,
                Status = equipment.Status,
                CalibrationValidUntil = equipment.CalibrationValidUntil
            });
        }

        await _context.SaveChangesAsync();
    }
}