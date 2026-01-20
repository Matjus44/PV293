using MassTransit;
using EquipmentService.Api.Services;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Consumers;

public class InspectionCompletedConsumer : IConsumer<InspectionCompleted>
{
    private readonly IEquipmentService _equipmentService;
    private readonly ILogger<InspectionCompletedConsumer> _logger;

    public InspectionCompletedConsumer(
        IEquipmentService equipmentService,
        ILogger<InspectionCompletedConsumer> logger)
    {
        _equipmentService = equipmentService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<InspectionCompleted> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received InspectionCompleted event: InspectionId={InspectionId}, EquipmentId={EquipmentId}, Status={Status}",
            message.InspectionId, message.EquipmentId, message.Status);

        // only process if there's an equipment ID
        if (message.EquipmentId == null)
        {
            _logger.LogDebug("Skipping manual inspection (no equipment ID)");
            return;
        }

        // determine if inspection passed based on status
        bool passed = message.Status == InspectionStatus.Passed;

        await _equipmentService.HandleInspectionCompletedAsync(message.EquipmentId.Value, passed);
    }
}