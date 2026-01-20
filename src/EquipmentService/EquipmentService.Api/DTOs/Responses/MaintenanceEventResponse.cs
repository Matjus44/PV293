using Shared.Contracts.Enums;

namespace EquipmentService.Api.DTOs.Responses;

public record MaintenanceEventResponse
{
    public Guid Id { get; init; }
    public Guid EquipmentId { get; init; }
    public MaintenanceType Type { get; init; }
    public DateTime StartedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public required string PerformedBy { get; init; }
    public required string Description { get; init; }
    public string? Notes { get; init; }
    public DateTime CreatedAt { get; init; }
    public bool IsInProgress => CompletedAt == null;
}