using Microsoft.EntityFrameworkCore;
using MassTransit;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Infrastructure;
using Shared.Contracts.Events;

namespace InspectionService.Api.Features.Consumers;

public class HandleEquipmentRegistered : IConsumer<EquipmentRegistered>
{
    private readonly InspectionDbContext _context;
    private readonly ILogger<HandleEquipmentRegistered> _logger;

    public HandleEquipmentRegistered(InspectionDbContext context, ILogger<HandleEquipmentRegistered> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<EquipmentRegistered> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received EquipmentRegistered: EquipmentId={EquipmentId}, Identifier={Identifier}",
            message.EquipmentId, message.Identifier);

        var existing = await _context.CachedEquipmentStatuses
            .FirstOrDefaultAsync(e => e.EquipmentId == message.EquipmentId);

        if (existing != null)
        {
            existing.Identifier = message.Identifier;
            existing.Status = message.Status;
            existing.SyncedAt = DateTime.UtcNow;
        }
        else
        {
            var cached = new CachedEquipmentStatus
            {
                EquipmentId = message.EquipmentId,
                Identifier = message.Identifier,
                Status = message.Status,
                CalibrationValidUntil = null,
                SyncedAt = DateTime.UtcNow
            };

            _context.CachedEquipmentStatuses.Add(cached);
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Cached equipment status for EquipmentId={EquipmentId}", message.EquipmentId);
    }
}
