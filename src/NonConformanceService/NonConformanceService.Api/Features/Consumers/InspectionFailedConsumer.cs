using MassTransit;
using NonConformanceService.Api.Infrastructure;
using NonConformanceService.Api.Domain.Entities;
using Shared.Contracts.Events;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Consumers;

/// <summary>
/// Consumes InspectionFailed events from InspectionService.
/// Automatically creates an NCR when an inspection fails, with a suggested disposition
/// based on the number of failed measurements.
/// </summary>
public class InspectionFailedConsumer : IConsumer<InspectionFailed>
{
    private readonly NcrDbContext _db;

    public InspectionFailedConsumer(NcrDbContext db)
    {
        _db = db;
    }

    public async Task Consume(ConsumeContext<InspectionFailed> context)
    {
        var message = context.Message;

        // Simple heuristic for auto-suggesting disposition based on severity
        string SuggestDisposition(FailedMeasurement[] failed)
        {
            if (failed.Length == 0) return Disposition.Rework.ToString();
            if (failed.Length >= 3) return Disposition.Scrap.ToString();    // Many failures = likely scrap
            if (failed.Length == 2) return Disposition.Rework.ToString();   // Moderate = rework
            return Disposition.UseAsIs.ToString();                           // Minor = may be usable
        }

        var suggestion = SuggestDisposition(message.FailedMeasurements);

        var ncr = new NonConformanceReport
        {
            Id = Guid.NewGuid(),
            InspectionId = message.InspectionId,
            ProductId = message.ProductId,
            Status = NcrStatus.Open,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Notes = $"Auto-created from failed inspection. Failed measurements: {message.FailedMeasurements.Length}. SuggestedDisposition: {suggestion}"
        };

        _db.NonConformanceReports.Add(ncr);
        await _db.SaveChangesAsync(context.CancellationToken);

        await context.Publish(new NcrCreated
        {
            NcrId = ncr.Id,
            InspectionId = ncr.InspectionId,
            ProductId = ncr.ProductId
        });
    }
}
