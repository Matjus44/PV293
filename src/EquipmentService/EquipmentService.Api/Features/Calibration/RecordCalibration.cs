using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Domain.Entities;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Features.Calibration;

public static class RecordCalibration
{
    public record Request(
        DateTime? CalibratedAt,
        string CalibratedBy,
        DateTime ValidUntil,
        string? CertificateReference,
        string? Notes
    );

    public record Response(
        Guid Id,
        Guid EquipmentId,
        DateTime CalibratedAt,
        string CalibratedBy,
        DateTime ValidUntil,
        string? CertificateReference,
        string? Notes,
        DateTime CreatedAt
    );

    public class Endpoint : ControllerBase
    {
        [HttpPost("/api/equipment/{equipmentId:guid}/calibration")]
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

            var calibrationRecord = new CalibrationRecord
            {
                Id = Guid.NewGuid(),
                EquipmentId = equipmentId,
                CalibratedAt = request.CalibratedAt ?? DateTime.UtcNow,
                CalibratedBy = request.CalibratedBy,
                ValidUntil = request.ValidUntil,
                CertificateReference = request.CertificateReference,
                Notes = request.Notes,
                CreatedAt = DateTime.UtcNow
            };

            context.CalibrationRecords.Add(calibrationRecord);

            // update equipments calibration validity
            equipment.UpdateCalibrationValidity(request.ValidUntil);

            await context.SaveChangesAsync();

            logger.LogInformation(
                "Recorded calibration for equipment {Identifier}: valid until {ValidUntil}",
                equipment.Identifier, request.ValidUntil);

            await publishEndpoint.Publish(new CalibrationRecorded
            {
                EquipmentId = equipment.Id,
                CalibrationRecordId = calibrationRecord.Id,
                CalibratedAt = calibrationRecord.CalibratedAt,
                CalibratedBy = calibrationRecord.CalibratedBy,
                ValidUntil = calibrationRecord.ValidUntil,
                CertificateReference = calibrationRecord.CertificateReference
            });

            await publishEndpoint.Publish(new EquipmentStatusChanged
            {
                EquipmentId = equipment.Id,
                Identifier = equipment.Identifier,
                Status = equipment.Status,
                CalibrationValidUntil = equipment.CalibrationValidUntil
            });

            var response = new Response(
                calibrationRecord.Id,
                calibrationRecord.EquipmentId,
                calibrationRecord.CalibratedAt,
                calibrationRecord.CalibratedBy,
                calibrationRecord.ValidUntil,
                calibrationRecord.CertificateReference,
                calibrationRecord.Notes,
                calibrationRecord.CreatedAt
            );

            return Results.Created($"/api/equipment/{equipmentId}", response);
        }
    }
}