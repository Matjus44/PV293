using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Policies;

public class EquipmentAvailabilityPolicy :
    IConsumer<EquipmentRegistered>,
    IConsumer<EquipmentUpdated>,
    IConsumer<EquipmentDecommissioned>,
    IConsumer<EquipmentOperational>,
    IConsumer<EquipmentFlagged>,
    IConsumer<CalibrationInvalidated>,
    IConsumer<CalibrationRecorded>,
    IConsumer<MaintenanceStarted>,
    IConsumer<MaintenanceCompleted>
{
    private readonly EquipmentDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<EquipmentAvailabilityPolicy> _logger;

    public EquipmentAvailabilityPolicy(
        EquipmentDbContext context,
        IPublishEndpoint publishEndpoint,
        ILogger<EquipmentAvailabilityPolicy> logger)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<EquipmentRegistered> context)
    {
        await PublishStatusChanged(context.Message.EquipmentId, "EquipmentRegistered");
    }

    public async Task Consume(ConsumeContext<EquipmentUpdated> context)
    {
        await PublishStatusChanged(context.Message.EquipmentId, "EquipmentUpdated");
    }

    public async Task Consume(ConsumeContext<EquipmentDecommissioned> context)
    {
        await PublishStatusChanged(context.Message.EquipmentId, "EquipmentDecommissioned");
    }

    public async Task Consume(ConsumeContext<EquipmentOperational> context)
    {
        await PublishStatusChanged(context.Message.EquipmentId, "EquipmentOperational");
    }

    public async Task Consume(ConsumeContext<EquipmentFlagged> context)
    {
        await PublishStatusChanged(context.Message.EquipmentId, "EquipmentFlagged");
    }

    public async Task Consume(ConsumeContext<CalibrationInvalidated> context)
    {
        await PublishStatusChanged(context.Message.EquipmentId, "CalibrationInvalidated");
    }

    public async Task Consume(ConsumeContext<CalibrationRecorded> context)
    {
        await PublishStatusChanged(context.Message.EquipmentId, "CalibrationRecorded");
    }

    public async Task Consume(ConsumeContext<MaintenanceStarted> context)
    {
        await PublishStatusChanged(context.Message.EquipmentId, "MaintenanceStarted");
    }

    public async Task Consume(ConsumeContext<MaintenanceCompleted> context)
    {
        await PublishStatusChanged(context.Message.EquipmentId, "MaintenanceCompleted");
    }

    private async Task PublishStatusChanged(Guid equipmentId, string triggerEvent)
    {
        var equipment = await _context.Equipment
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == equipmentId);

        if (equipment == null)
        {
            _logger.LogWarning(
                "EquipmentAvailabilityPolicy: Equipment {EquipmentId} not found for {TriggerEvent}",
                equipmentId, triggerEvent);
            return;
        }

        _logger.LogInformation(
            "EquipmentAvailabilityPolicy: Publishing EquipmentStatusChanged for {Identifier} (triggered by {TriggerEvent})",
            equipment.Identifier, triggerEvent);

        await _publishEndpoint.Publish(new EquipmentStatusChanged
        {
            EquipmentId = equipment.Id,
            Identifier = equipment.Identifier,
            Status = equipment.Status,
            CalibrationValidUntil = equipment.CalibrationValidUntil
        });
    }
}