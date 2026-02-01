using Microsoft.EntityFrameworkCore;
using MassTransit;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace InspectionService.Api.Features.Inspections.SubmitInspection;

public class Handler
{
    private readonly InspectionDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<Handler> _logger;

    public Handler(
        InspectionDbContext context,
        IPublishEndpoint publishEndpoint,
        ILogger<Handler> logger)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task<IResult> HandleAsync(Request request)
    {
        var inspectionId = Guid.NewGuid();

        // Step 1: Load equipment and publish EquipmentChosen
        var equipment = await LoadEquipmentAsync(request.EquipmentId);
        if (request.EquipmentId.HasValue && equipment != null)
        {
            await PublishEquipmentChosenAsync(inspectionId, request.EquipmentId.Value, equipment.Identifier);
        }

        // Step 2: Publish InspectionSubmitted
        await PublishInspectionSubmittedAsync(inspectionId, request);

        // Step 3a: Create inspection entity
        var inspection = CreateInspectionEntity(inspectionId, request);

        // Step 3b: Load quality rules
        var rules = await LoadQualityRulesAsync(request.ProductId);
        if (rules.Count == 0)
        {
            return Results.BadRequest(new { message = $"No quality rules found for product {request.ProductId}" });
        }

        // Step 3c: Evaluate measurements
        var (measurementResults, failedMeasurements, passedCount, failedCount) =
            EvaluateMeasurements(inspection, request.Measurements, rules);

        _context.Inspections.Add(inspection);
        await _context.SaveChangesAsync();

        // Publish InspectionDataRecorded
        await PublishInspectionDataRecordedAsync(inspectionId, request.ProductId, request.Measurements.Count);

        // Step 4: Validate equipment for automated sources
        var validationResult = await ValidateEquipmentForAutomatedSourceAsync(
            request, inspectionId, equipment, inspection, failedMeasurements);
        if (validationResult != null)
        {
            return validationResult;
        }

        // Steps 5-6: Publish evaluation events
        var allPassed = failedCount == 0;
        await PublishEvaluationEventsAsync(inspectionId, request.ProductId, passedCount, failedCount, allPassed);

        // Update inspection status
        inspection.Status = allPassed ? InspectionStatus.Passed : InspectionStatus.Failed;
        inspection.CompletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Inspection {InspectionId} completed with status {Status} for product {ProductId}",
            inspection.Id, inspection.Status, request.ProductId);

        // Step 7: Publish outcome events
        await PublishOutcomeEventsAsync(inspection, allPassed, failedMeasurements);

        var response = new Response(
            inspection.Id,
            inspection.Status,
            measurementResults,
            null
        );

        return Results.Created($"/api/inspections/{inspection.Id}", response);
    }

    private async Task<CachedEquipmentStatus?> LoadEquipmentAsync(Guid? equipmentId)
    {
        if (!equipmentId.HasValue)
        {
            return null;
        }

        return await _context.CachedEquipmentStatuses
            .FirstOrDefaultAsync(e => e.EquipmentId == equipmentId.Value);
    }

    private async Task PublishEquipmentChosenAsync(Guid inspectionId, Guid equipmentId, string equipmentIdentifier)
    {
        await _publishEndpoint.Publish(new EquipmentChosen
        {
            InspectionId = inspectionId,
            EquipmentId = equipmentId,
            EquipmentIdentifier = equipmentIdentifier
        });
    }

    private async Task PublishInspectionSubmittedAsync(Guid inspectionId, Request request)
    {
        await _publishEndpoint.Publish(new InspectionSubmitted
        {
            InspectionId = inspectionId,
            ProductId = request.ProductId,
            EquipmentId = request.EquipmentId,
            SourceType = request.SourceType
        });
    }

    private static Inspection CreateInspectionEntity(Guid inspectionId, Request request)
    {
        return new Inspection
        {
            Id = inspectionId,
            ProductId = request.ProductId,
            EquipmentId = request.EquipmentId,
            SourceType = request.SourceType,
            Inspector = request.Inspector,
            Notes = request.Notes,
            CreatedAt = DateTime.UtcNow
        };
    }

    private async Task<Dictionary<Guid, CachedQualityRule>> LoadQualityRulesAsync(Guid productId)
    {
        return await _context.CachedQualityRules
            .Where(r => r.ProductId == productId)
            .ToDictionaryAsync(r => r.ParameterId);
    }

    private (List<MeasurementResult> Results, List<FailedMeasurement> Failed, int PassedCount, int FailedCount)
        EvaluateMeasurements(
            Inspection inspection,
            List<MeasurementInput> inputs,
            Dictionary<Guid, CachedQualityRule> rules)
    {
        var measurementResults = new List<MeasurementResult>();
        var failedMeasurements = new List<FailedMeasurement>();
        var passedCount = 0;
        var failedCount = 0;

        foreach (var input in inputs)
        {
            var (result, failed) = EvaluateSingleMeasurement(inspection, input, rules, ref passedCount, ref failedCount);
            measurementResults.Add(result);
            if (failed != null)
            {
                failedMeasurements.Add(failed);
            }
        }

        return (measurementResults, failedMeasurements, passedCount, failedCount);
    }

    private (MeasurementResult Result, FailedMeasurement? Failed) EvaluateSingleMeasurement(
        Inspection inspection,
        MeasurementInput input,
        Dictionary<Guid, CachedQualityRule> rules,
        ref int passedCount,
        ref int failedCount)
    {
        var measurement = new Measurement
        {
            Id = Guid.NewGuid(),
            InspectionId = inspection.Id,
            ParameterId = input.ParameterId,
            ParameterName = input.ParameterName,
            MeasuredValue = input.MeasuredValue
        };

        FailedMeasurement? failed = null;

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

                failed = new FailedMeasurement
                {
                    ParameterId = input.ParameterId,
                    ParameterName = input.ParameterName,
                    MeasuredValue = input.MeasuredValue,
                    ExpectedValue = rule.ExpectedValue?.ToString(),
                    Tolerance = rule.Tolerance?.ToString(),
                    DeviationNote = measurement.DeviationNote
                };
            }
        }
        else
        {
            // No rule for this parameter - mark as passed but note it
            measurement.Passed = true;
            measurement.DeviationNote = "No quality rule defined for this parameter";
            passedCount++;
        }

        inspection.Measurements.Add(measurement);

        return (new MeasurementResult(
            input.ParameterId,
            input.ParameterName,
            input.MeasuredValue,
            measurement.Passed ?? false,
            measurement.DeviationNote
        ), failed);
    }

    private async Task<IResult?> ValidateEquipmentForAutomatedSourceAsync(
        Request request,
        Guid inspectionId,
        CachedEquipmentStatus? equipment,
        Inspection inspection,
        List<FailedMeasurement> failedMeasurements)
    {
        if (request.SourceType == SourceType.Manual)
        {
            return null;
        }

        if (!request.EquipmentId.HasValue)
        {
            var rejectionReason = "EquipmentId is required for non-manual inspections";
            await PublishEquipmentRejectionEventsAsync(
                inspectionId, request.ProductId, null, rejectionReason, failedMeasurements);
            return Results.BadRequest(new { message = rejectionReason });
        }

        if (equipment == null)
        {
            var rejectionReason = $"Equipment {request.EquipmentId} not found in cache";
            await PublishEquipmentRejectionEventsAsync(
                inspectionId, request.ProductId, request.EquipmentId.Value, rejectionReason, failedMeasurements);
            return Results.BadRequest(new { message = rejectionReason });
        }

        if (!equipment.IsValidForInspection())
        {
            var rejectionReason = equipment.Status != EquipmentStatus.Operational
                ? $"Equipment {equipment.Identifier} is not operational (status: {equipment.Status})"
                : $"Equipment {equipment.Identifier} has expired calibration";

            await PublishEquipmentRejectionEventsAsync(
                inspectionId, request.ProductId, request.EquipmentId.Value, rejectionReason, failedMeasurements);

            inspection.Status = InspectionStatus.Rejected;
            inspection.CompletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Results.BadRequest(new { message = rejectionReason });
        }

        // Equipment is valid - publish EquipmentApproved
        await _publishEndpoint.Publish(new EquipmentApproved
        {
            InspectionId = inspectionId,
            EquipmentId = request.EquipmentId.Value
        });

        return null;
    }

    private async Task PublishInspectionDataRecordedAsync(Guid inspectionId, Guid productId, int measurementCount)
    {
        await _publishEndpoint.Publish(new InspectionDataRecorded
        {
            InspectionId = inspectionId,
            ProductId = productId,
            MeasurementCount = measurementCount
        });
    }

    private async Task PublishEvaluationEventsAsync(
        Guid inspectionId,
        Guid productId,
        int passedCount,
        int failedCount,
        bool allPassed)
    {
        await _publishEndpoint.Publish(new InspectionEvaluated
        {
            InspectionId = inspectionId,
            ProductId = productId,
            PassedCount = passedCount,
            FailedCount = failedCount
        });

        await _publishEndpoint.Publish(new EvaluationResultRecorded
        {
            InspectionId = inspectionId,
            AllPassed = allPassed
        });
    }

    private async Task PublishOutcomeEventsAsync(
        Inspection inspection,
        bool allPassed,
        List<FailedMeasurement> failedMeasurements)
    {
        await _publishEndpoint.Publish(new InspectionCompleted
        {
            InspectionId = inspection.Id,
            ProductId = inspection.ProductId,
            EquipmentId = inspection.EquipmentId,
            Status = inspection.Status
        });

        if (allPassed)
        {
            await _publishEndpoint.Publish(new InspectionPassed
            {
                InspectionId = inspection.Id,
                ProductId = inspection.ProductId,
                EquipmentId = inspection.EquipmentId
            });
        }
        else
        {
            await _publishEndpoint.Publish(new InspectionFailed
            {
                InspectionId = inspection.Id,
                ProductId = inspection.ProductId,
                EquipmentId = inspection.EquipmentId,
                FailedMeasurements = failedMeasurements.ToArray()
            });
        }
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

    private async Task PublishEquipmentRejectionEventsAsync(
        Guid inspectionId,
        Guid productId,
        Guid? equipmentId,
        string reason,
        List<FailedMeasurement> failedMeasurements)
    {
        if (equipmentId.HasValue)
        {
            await _publishEndpoint.Publish(new EquipmentRejected
            {
                InspectionId = inspectionId,
                EquipmentId = equipmentId.Value,
                Reason = reason
            });
        }

        await _publishEndpoint.Publish(new InspectionFailed
        {
            InspectionId = inspectionId,
            ProductId = productId,
            EquipmentId = equipmentId,
            FailedMeasurements = failedMeasurements.ToArray()
        });
    }
}
