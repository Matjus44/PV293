using Shared.Contracts.Enums;

namespace EquipmentService.Api.DTOs.Responses;

public record FlaggedEquipmentResponse
{
    public Guid Id { get; init; }
    public required string Identifier { get; init; }
    public required string Name { get; init; }
    public EquipmentType Type { get; init; }
    public string? Location { get; init; }
    public int ConsecutiveFailureCount { get; init; }
    public required string FlagReason { get; init; }
    public DateTime? CalibrationValidUntil { get; init; }
}