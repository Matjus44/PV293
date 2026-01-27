using Microsoft.EntityFrameworkCore;
using MassTransit;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Infrastructure;
using Shared.Contracts.Events;

namespace InspectionService.Api.Features.Consumers;

public class HandleEquipmentStatusChanged : IConsumer<EquipmentStatusChanged>
{
    private readonly InspectionDbContext _context;
    private readonly ILogger<HandleEquipmentStatusChanged> _logger;

    public HandleEquipmentStatusChanged(InspectionDbContext context, ILogger<HandleEquipmentStatusChanged> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<EquipmentStatusChanged> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received EquipmentStatusChanged: EquipmentId={EquipmentId}, Status={Status}",
            message.EquipmentId, message.Status);

        var existing = await _context.CachedEquipmentStatuses
            .FirstOrDefaultAsync(e => e.EquipmentId == message.EquipmentId);

        if (existing != null)
        {
            existing.Identifier = message.Identifier;
            existing.Status = message.Status;
            existing.CalibrationValidUntil = message.CalibrationValidUntil;
            existing.SyncedAt = DateTime.UtcNow;
        }
        else
        {
            var cached = new CachedEquipmentStatus
            {
                EquipmentId = message.EquipmentId,
                Identifier = message.Identifier,
                Status = message.Status,
                CalibrationValidUntil = message.CalibrationValidUntil,
                SyncedAt = DateTime.UtcNow
            };

            _context.CachedEquipmentStatuses.Add(cached);
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated cached equipment status for EquipmentId={EquipmentId}", message.EquipmentId);
    }
}
