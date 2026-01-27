using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;

namespace EquipmentService.Api.Features.Equipment;

public static class GetEquipment
{
    public record CalibrationRecordDto(
        Guid Id,
        DateTime CalibratedAt,
        string CalibratedBy,
        DateTime ValidUntil,
        string? CertificateReference,
        string? Notes,
        DateTime CreatedAt
    );

    public record MaintenanceEventDto(
        Guid Id,
        MaintenanceType Type,
        DateTime StartedAt,
        DateTime? CompletedAt,
        string PerformedBy,
        string Description,
        string? Notes,
        DateTime CreatedAt
    );

    public record Response(
        Guid Id,
        string Identifier,
        string Name,
        EquipmentType Type,
        string? Location,
        EquipmentStatus Status,
        int ConsecutiveFailureCount,
        DateTime? CalibrationValidUntil,
        bool IsCalibrationValid,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        IEnumerable<CalibrationRecordDto> CalibrationRecords,
        IEnumerable<MaintenanceEventDto> MaintenanceEvents
    );

    public class Endpoint : ControllerBase
    {
        [HttpGet("/api/equipment/{id:guid}")]
        public static async Task<IResult> Handle(
            Guid id,
            EquipmentDbContext context)
        {
            var equipment = await context.Equipment
                .Include(e => e.CalibrationRecords.OrderByDescending(c => c.CalibratedAt))
                .Include(e => e.MaintenanceEvents.OrderByDescending(m => m.StartedAt))
                .FirstOrDefaultAsync(e => e.Id == id && !e.IsDecommissioned);

            if (equipment == null)
            {
                return Results.NotFound(new { message = $"Equipment with ID {id} not found." });
            }

            var response = new Response(
                equipment.Id,
                equipment.Identifier,
                equipment.Name,
                equipment.Type,
                equipment.Location,
                equipment.Status,
                equipment.ConsecutiveFailureCount,
                equipment.CalibrationValidUntil,
                equipment.CalibrationValidUntil.HasValue && equipment.CalibrationValidUntil.Value > DateTime.UtcNow,
                equipment.CreatedAt,
                equipment.UpdatedAt,
                equipment.CalibrationRecords.Select(c => new CalibrationRecordDto(
                    c.Id,
                    c.CalibratedAt,
                    c.CalibratedBy,
                    c.ValidUntil,
                    c.CertificateReference,
                    c.Notes,
                    c.CreatedAt
                )),
                equipment.MaintenanceEvents.Select(m => new MaintenanceEventDto(
                    m.Id,
                    m.Type,
                    m.StartedAt,
                    m.CompletedAt,
                    m.PerformedBy,
                    m.Description,
                    m.Notes,
                    m.CreatedAt
                ))
            );

            return Results.Ok(response);
        }
    }
}