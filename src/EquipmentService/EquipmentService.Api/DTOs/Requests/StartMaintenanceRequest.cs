using Shared.Contracts.Enums;

namespace EquipmentService.Api.DTOs.Requests;

public record StartMaintenanceRequest
{
    public required MaintenanceType Type { get; init; }
    public required string PerformedBy { get; init; }
    public required string Description { get; init; }
    public string? Notes { get; init; }
}