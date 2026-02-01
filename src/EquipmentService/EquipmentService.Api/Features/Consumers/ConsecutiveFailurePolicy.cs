using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Consumers;

public class ConsecutiveFailurePolicy : IConsumer<InspectionCompleted>
{
    private const int ConsecutiveFailureThreshold = 5;
    
    private readonly EquipmentDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<ConsecutiveFailurePolicy> _logger;

    public ConsecutiveFailurePolicy(
        EquipmentDbContext context,
        IPublishEndpoint publishEndpoint,
        ILogger<ConsecutiveFailurePolicy> logger)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<InspectionCompleted> context)
    {
        var message = context.Message;

        if (message.EquipmentId == null)
        {
            _logger.LogDebug("ConsecutiveFailurePolicy: No equipment associated with inspection");
            return;
        }

        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == message.EquipmentId && !e.IsDecommissioned);

        if (equipment == null)
        {
            _logger.LogWarning(
                "ConsecutiveFailurePolicy: Equipment {EquipmentId} not found",
                message.EquipmentId);
            return;
        }

        // track consecutive failures
        if (message.Status == InspectionStatus.Failed)
        {
            equipment.ConsecutiveFailureCount++;
            _logger.LogInformation(
                "ConsecutiveFailurePolicy: Equipment {Identifier} failure count: {Count}",
                equipment.Identifier, equipment.ConsecutiveFailureCount);

            // check if threshold exceeded
            if (equipment.ConsecutiveFailureCount >= ConsecutiveFailureThreshold)
            {
                equipment.Flag();
                
                _logger.LogWarning(
                    "ConsecutiveFailurePolicy: Equipment {Identifier} flagged after {Count} consecutive failures",
                    equipment.Identifier, equipment.ConsecutiveFailureCount);

                await _publishEndpoint.Publish(new EquipmentFlagged
                {
                    EquipmentId = equipment.Id,
                    Reason = $"Exceeded {ConsecutiveFailureThreshold} consecutive inspection failures",
                    ConsecutiveFailureCount = equipment.ConsecutiveFailureCount
                });
            }
        }
        else if (message.Status == InspectionStatus.Passed)
        {
            // reset counter on success
            if (equipment.ConsecutiveFailureCount > 0)
            {
                _logger.LogInformation(
                    "ConsecutiveFailurePolicy: Equipment {Identifier} passed, resetting failure count from {Count}",
                    equipment.Identifier, equipment.ConsecutiveFailureCount);
                equipment.ConsecutiveFailureCount = 0;
            }
        }

        equipment.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }
}