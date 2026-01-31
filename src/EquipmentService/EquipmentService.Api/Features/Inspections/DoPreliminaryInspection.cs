using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Inspection;

public static class DoPreliminaryInspection
{
    public record Request(
        string InspectedBy,
        string InspectionResult,
        string? Notes
    );

    public record Response(
        Guid EquipmentId,
        string Identifier,
        string InspectedBy,
        string InspectionResult,
        string? Notes,
        DateTime InspectedAt
    );

    public class Endpoint
    {
        public static async Task<IResult> Handle(
            Guid equipmentId,
            [FromBody] Request request,
            EquipmentDbContext context,
            IPublishEndpoint publishEndpoint,
            ILogger<Endpoint> logger)
        {
            var equipment = await context.Equipment
                .FirstOrDefaultAsync(e => e.Id == equipmentId && !e.IsDecommissioned);

            if (equipment == null)
            {
                return Results.NotFound(new { message = $"Equipment with ID {equipmentId} not found." });
            }

            // validate inspection result
            var validResults = new[] { "NeedsMaintenance", "NeedsCalibration", "Operational", "NeedsReplacement" };
            if (!validResults.Contains(request.InspectionResult))
            {
                return Results.BadRequest(new 
                { 
                    message = $"Invalid inspection result. Valid values: {string.Join(", ", validResults)}" 
                });
            }

            logger.LogInformation(
                "Preliminary inspection performed on equipment {Identifier} by {InspectedBy}. Result: {Result}",
                equipment.Identifier, request.InspectedBy, request.InspectionResult);

            await publishEndpoint.Publish(new EquipmentInspected
            {
                EquipmentId = equipment.Id,
                InspectedBy = request.InspectedBy,
                InspectionResult = request.InspectionResult,
                Notes = request.Notes
            });

            return Results.Ok(new Response(
                equipment.Id,
                equipment.Identifier,
                request.InspectedBy,
                request.InspectionResult,
                request.Notes,
                DateTime.UtcNow
            ));
        }
    }
}