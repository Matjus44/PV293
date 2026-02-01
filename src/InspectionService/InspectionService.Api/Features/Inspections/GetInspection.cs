using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InspectionService.Api.Infrastructure;

namespace InspectionService.Api.Features.Inspections;

public class GetInspectionEndpoint : ControllerBase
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

        var response = new GetInspectionResponse(
            inspection.Id,
            inspection.ProductId,
            inspection.EquipmentId,
            inspection.SourceType,
            inspection.Status,
            inspection.Inspector,
            inspection.Notes,
            inspection.CreatedAt,
            inspection.CompletedAt,
            inspection.Measurements.Select(m => new GetInspectionMeasurementDto(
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
