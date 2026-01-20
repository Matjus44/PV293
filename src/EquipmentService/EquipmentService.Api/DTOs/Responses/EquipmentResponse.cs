using Shared.Contracts.Enums;

namespace EquipmentService.Api.DTOs.Responses;

public record EquipmentResponse
{
    public Guid Id { get; init; }
    public required string Identifier { get; init; }
    public required string Name { get; init; }
    public EquipmentType Type { get; init; }
    public string? Location { get; init; }
    public EquipmentStatus Status { get; init; }
    public int ConsecutiveFailureCount { get; init; }
    public DateTime? CalibrationValidUntil { get; init; }
    public bool IsCalibrationValid { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}

public record EquipmentDetailResponse : EquipmentResponse
{
    public IEnumerable<CalibrationRecordResponse> CalibrationRecords { get; init; } = [];
    public IEnumerable<MaintenanceEventResponse> MaintenanceEvents { get; init; } = [];
}

public record EquipmentListResponse
{
    public IEnumerable<EquipmentResponse> Items { get; init; } = [];
    public int TotalCount { get; init; }
}