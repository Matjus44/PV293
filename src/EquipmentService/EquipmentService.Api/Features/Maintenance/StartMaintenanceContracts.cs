using Shared.Contracts.Enums;

namespace EquipmentService.Api.Features.Maintenance;

public record StartMaintenanceRequest(
    MaintenanceType Type,
    string PerformedBy,
    string Description,
    string? Notes
);

public record StartMaintenanceResponse(
    Guid Id,
    Guid EquipmentId,
    MaintenanceType Type,
    DateTime StartedAt,
    string PerformedBy,
    string Description,
    string? Notes,
    DateTime CreatedAt
);
