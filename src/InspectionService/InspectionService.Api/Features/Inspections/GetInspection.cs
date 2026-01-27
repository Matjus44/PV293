using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InspectionService.Api.Infrastructure;
using Shared.Contracts.Enums;

namespace InspectionService.Api.Features.Inspections;

public static class GetInspection
{
    public record MeasurementDto(
        Guid Id,
        Guid ParameterId,
        string ParameterName,
        string MeasuredValue,
        bool? Passed,
        string? DeviationNote
    );

    public record Response(
        Guid Id,
        Guid ProductId,
        Guid? EquipmentId,
        SourceType SourceType,
        InspectionStatus Status,
        string? Inspector,
        string? Notes,
        DateTime CreatedAt,
        DateTime? CompletedAt,
        List<MeasurementDto> Measurements
    );

    public class Endpoint : ControllerBase
    {
        [HttpGet("/api/inspections/{id:guid}")]
        public static async Task<IResult> Handle(
            [FromRoute] Guid id,
            InspectionDbContext context)
        {
            var inspection = await context.Inspections
                .Include(i => i.Measurements)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (inspection == null)
            {
                return Results.NotFound(new { message = $"Inspection {id} not found" });
            }

            var response = new Response(
                inspection.Id,
                inspection.ProductId,
                inspection.EquipmentId,
                inspection.SourceType,
                inspection.Status,
                inspection.Inspector,
                inspection.Notes,
                inspection.CreatedAt,
                inspection.CompletedAt,
                inspection.Measurements.Select(m => new MeasurementDto(
                    m.Id,
                    m.ParameterId,
                    m.ParameterName,
                    m.MeasuredValue,
                    m.Passed,
                    m.DeviationNote
                )).ToList()
            );

            return Results.Ok(response);
        }
    }
}
