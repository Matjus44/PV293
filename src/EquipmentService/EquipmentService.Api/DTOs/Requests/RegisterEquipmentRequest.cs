using Shared.Contracts.Enums;

namespace EquipmentService.Api.DTOs.Requests;

public record RegisterEquipmentRequest
{
    public required string Identifier { get; init; }
    public required string Name { get; init; }
    public required EquipmentType Type { get; init; }
    public string? Location { get; init; }
}