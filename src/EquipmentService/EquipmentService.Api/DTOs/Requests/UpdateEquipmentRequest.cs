namespace EquipmentService.Api.DTOs.Requests;

public record UpdateEquipmentRequest
{
    public required string Identifier { get; init; }
    public required string Name { get; init; }
    public string? Location { get; init; }
}