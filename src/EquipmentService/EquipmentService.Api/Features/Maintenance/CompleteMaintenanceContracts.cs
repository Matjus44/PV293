using Shared.Contracts.Enums;

namespace EquipmentService.Api.Features.Maintenance;

public record CompleteMaintenanceRequest(
    string? Notes,
    bool MarkAsOperational = true
);

public record CompleteMaintenanceResponse(
    Guid Id,
    Guid EquipmentId,
    MaintenanceType Type,
    DateTime StartedAt,
    DateTime? CompletedAt,
    string PerformedBy,
    string Description,
    string? Notes,
    DateTime CreatedAt
);
