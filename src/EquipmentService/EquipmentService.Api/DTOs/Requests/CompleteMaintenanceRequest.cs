namespace EquipmentService.Api.DTOs.Requests;

public record CompleteMaintenanceRequest
{
    public string? Notes { get; init; }
    public bool MarkAsOperational { get; init; } = true;
}