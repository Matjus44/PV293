using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace InspectionService.Api.Features.Inspections;

public static class SubmitInspection
{
    public record MeasurementInput(
        Guid ParameterId,
        string ParameterName,
        string MeasuredValue
    );

    public record Request(
        Guid ProductId,
        Guid? EquipmentId,
        SourceType SourceType,
        string? Inspector,
        string? Notes,
        List<MeasurementInput> Measurements
    );

    public record MeasurementResult(
        Guid ParameterId,
        string ParameterName,
        string MeasuredValue,
        bool Passed,
        string? DeviationNote
    );

    public record Response(
        Guid InspectionId,
        InspectionStatus Status,
        List<MeasurementResult> Measurements,
        string? RejectionReason
    );

    public class Endpoint : ControllerBase
    {
        [HttpPost("/api/inspections")]
        public static async Task<IResult> Handle(
            [FromBody] Request request,
            InspectionDbContext context,
            IPublishEndpoint publishEndpoint,
            ILogger<Endpoint> logger)
        {
            var inspectionId = Guid.NewGuid();
            CachedEquipmentStatus? equipment = null;

            // Step 1: EquipmentChosen (if EquipmentId provided)
            if (request.EquipmentId.HasValue)
            {
                equipment = await context.CachedEquipmentStatuses
                    .FirstOrDefaultAsync(e => e.EquipmentId == request.EquipmentId.Value);

                if (equipment != null)
                {
                    await publishEndpoint.Publish(new EquipmentChosen
                    {
                        InspectionId = inspectionId,
                        EquipmentId = request.EquipmentId.Value,
                        EquipmentIdentifier = equipment.Identifier
                    });
                }
            }

            // Step 2: InspectionSubmitted
            await publishEndpoint.Publish(new InspectionSubmitted
            {
                InspectionId = inspectionId,
                ProductId = request.ProductId,
                EquipmentId = request.EquipmentId,
                SourceType = request.SourceType
            });

            // Step 3: Create inspection and record data
            var inspection = new Inspection
            {
                Id = inspectionId,
                ProductId = request.ProductId,
                EquipmentId = request.EquipmentId,
                SourceType = request.SourceType,
                Inspector = request.Inspector,
                Notes = request.Notes,
                CreatedAt = DateTime.UtcNow
            };

            // Get quality rules for this product
            var rules = await context.CachedQualityRules
                .Where(r => r.ProductId == request.ProductId)
                .ToDictionaryAsync(r => r.ParameterId);

            if (rules.Count == 0)
            {
                return Results.BadRequest(new { message = $"No quality rules found for product {request.ProductId}" });
            }

            var measurementResults = new List<MeasurementResult>();
            var failedMeasurements = new List<FailedMeasurement>();
            var passedCount = 0;
            var failedCount = 0;

            foreach (var input in request.Measurements)
            {
                var measurement = new Measurement
                {
                    Id = Guid.NewGuid(),
                    InspectionId = inspection.Id,
                    ParameterId = input.ParameterId,
                    ParameterName = input.ParameterName,
                    MeasuredValue = input.MeasuredValue
                };

                if (rules.TryGetValue(input.ParameterId, out var rule))
                {
                    var passed = rule.Evaluate(input.MeasuredValue);
                    measurement.Passed = passed;

                    if (passed)
                    {
                        passedCount++;
                    }
                    else
                    {
                        failedCount++;
                        measurement.DeviationNote = BuildDeviationNote(rule, input.MeasuredValue);

                        failedMeasurements.Add(new FailedMeasurement
                        {
                            ParameterId = input.ParameterId,
                            ParameterName = input.ParameterName,
                            MeasuredValue = input.MeasuredValue,
                            ExpectedValue = rule.ExpectedValue?.ToString(),
                            Tolerance = rule.Tolerance?.ToString(),
                            DeviationNote = measurement.DeviationNote
                        });
                    }

                    measurementResults.Add(new MeasurementResult(
                        input.ParameterId,
                        input.ParameterName,
                        input.MeasuredValue,
                        passed,
                        measurement.DeviationNote
                    ));
                }
                else
                {
                    // No rule for this parameter - mark as passed but note it
                    measurement.Passed = true;
                    measurement.DeviationNote = "No quality rule defined for this parameter";
                    passedCount++;

                    measurementResults.Add(new MeasurementResult(
                        input.ParameterId,
                        input.ParameterName,
                        input.MeasuredValue,
                        true,
                        measurement.DeviationNote
                    ));
                }

                inspection.Measurements.Add(measurement);
            }

            context.Inspections.Add(inspection);
            await context.SaveChangesAsync();

            // Step 3: InspectionDataRecorded
            await publishEndpoint.Publish(new InspectionDataRecorded
            {
                InspectionId = inspectionId,
                ProductId = request.ProductId,
                MeasurementCount = request.Measurements.Count
            });

            // Step 4: EquipmentValidityPolicy - validate equipment for CNC/VisualSystem sources
            if (request.SourceType != SourceType.Manual)
            {
                if (!request.EquipmentId.HasValue)
                {
                    var rejectionReason = "EquipmentId is required for non-manual inspections";
                    await PublishEquipmentRejectionAndInspectionFailed(
                        publishEndpoint, inspectionId, request.ProductId, null, rejectionReason, failedMeasurements);
                    return Results.BadRequest(new { message = rejectionReason });
                }

                if (equipment == null)
                {
                    var rejectionReason = $"Equipment {request.EquipmentId} not found in cache";
                    await PublishEquipmentRejectionAndInspectionFailed(
                        publishEndpoint, inspectionId, request.ProductId, request.EquipmentId.Value, rejectionReason, failedMeasurements);
                    return Results.BadRequest(new { message = rejectionReason });
                }

                if (!equipment.IsValidForInspection())
                {
                    var rejectionReason = equipment.Status != EquipmentStatus.Operational
                        ? $"Equipment {equipment.Identifier} is not operational (status: {equipment.Status})"
                        : $"Equipment {equipment.Identifier} has expired calibration";

                    await PublishEquipmentRejectionAndInspectionFailed(
                        publishEndpoint, inspectionId, request.ProductId, request.EquipmentId.Value, rejectionReason, failedMeasurements);

                    // Update inspection status
                    inspection.Status = InspectionStatus.Rejected;
                    inspection.CompletedAt = DateTime.UtcNow;
                    await context.SaveChangesAsync();

                    return Results.BadRequest(new { message = rejectionReason });
                }

                // Equipment is valid - publish EquipmentApproved
                await publishEndpoint.Publish(new EquipmentApproved
                {
                    InspectionId = inspectionId,
                    EquipmentId = request.EquipmentId.Value
                });
            }

            // Step 5: EvaluationLogicPolicy - InspectionEvaluated
            await publishEndpoint.Publish(new InspectionEvaluated
            {
                InspectionId = inspectionId,
                ProductId = request.ProductId,
                PassedCount = passedCount,
                FailedCount = failedCount
            });

            // Step 6: EvaluationResultRecorded
            var allPassed = failedCount == 0;
            await publishEndpoint.Publish(new EvaluationResultRecorded
            {
                InspectionId = inspectionId,
                AllPassed = allPassed
            });

            // Update inspection status
            inspection.Status = allPassed ? InspectionStatus.Passed : InspectionStatus.Failed;
            inspection.CompletedAt = DateTime.UtcNow;
            await context.SaveChangesAsync();

            logger.LogInformation(
                "Inspection {InspectionId} completed with status {Status} for product {ProductId}",
                inspection.Id, inspection.Status, request.ProductId);

            // Step 7: InspectionOutcomePolicy - InspectionPassed or InspectionFailed
            await publishEndpoint.Publish(new InspectionCompleted
            {
                InspectionId = inspection.Id,
                ProductId = inspection.ProductId,
                EquipmentId = inspection.EquipmentId,
                Status = inspection.Status
            });

            if (allPassed)
            {
                await publishEndpoint.Publish(new InspectionPassed
                {
                    InspectionId = inspection.Id,
                    ProductId = inspection.ProductId,
                    EquipmentId = inspection.EquipmentId
                });
            }
            else
            {
                await publishEndpoint.Publish(new InspectionFailed
                {
                    InspectionId = inspection.Id,
                    ProductId = inspection.ProductId,
                    EquipmentId = inspection.EquipmentId,
                    FailedMeasurements = failedMeasurements.ToArray()
                });
            }

            var response = new Response(
                inspection.Id,
                inspection.Status,
                measurementResults,
                null
            );

            return Results.Created($"/api/inspections/{inspection.Id}", response);
        }

        private static string BuildDeviationNote(CachedQualityRule rule, string measuredValue)
        {
            return rule.RuleType switch
            {
                RuleType.Range => $"Value {measuredValue} outside range [{rule.MinValue}, {rule.MaxValue}]",
                RuleType.Exact => $"Value {measuredValue} does not match expected {rule.ExpectedValue}",
                RuleType.Minimum => $"Value {measuredValue} below minimum {rule.MinValue}",
                RuleType.Maximum => $"Value {measuredValue} above maximum {rule.MaxValue}",
                RuleType.Tolerance => $"Value {measuredValue} outside tolerance {rule.ExpectedValue} +/- {rule.Tolerance}",
                _ => $"Value {measuredValue} failed validation"
            };
        }

        private static async Task PublishEquipmentRejectionAndInspectionFailed(
            IPublishEndpoint publishEndpoint,
            Guid inspectionId,
            Guid productId,
            Guid? equipmentId,
            string reason,
            List<FailedMeasurement> failedMeasurements)
        {
            if (equipmentId.HasValue)
            {
                await publishEndpoint.Publish(new EquipmentRejected
                {
                    InspectionId = inspectionId,
                    EquipmentId = equipmentId.Value,
                    Reason = reason
                });
            }

            await publishEndpoint.Publish(new InspectionFailed
            {
                InspectionId = inspectionId,
                ProductId = productId,
                EquipmentId = equipmentId,
                FailedMeasurements = failedMeasurements.ToArray()
            });
        }
    }
}
