using MassTransit;
using Microsoft.EntityFrameworkCore;
using NonConformanceService.Api.Infrastructure;
using Shared.Contracts.Events;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Domain.Features.Consumers;

public class InspectionPassedConsumer : IConsumer<InspectionPassed>
{
    private readonly NcrDbContext _db;
    private readonly IPublishEndpoint _publisher;

    public InspectionPassedConsumer(NcrDbContext db, IPublishEndpoint publisher)
    {
        _db = db;
        _publisher = publisher;
    }

    public async Task Consume(ConsumeContext<InspectionPassed> context)
    {
        var msg = context.Message;

        // Find NCRs that require verification and match by ReInspectionId or ProductId
        var candidates = await _db.NonConformanceReports
            .Where(n => n.Status == NcrStatus.VerificationRequired && (n.ReInspectionId == msg.InspectionId || n.ProductId == msg.ProductId))
            .ToListAsync(context.CancellationToken);

        foreach (var ncr in candidates)
        {
            // Only close if disposition is set
            if (ncr.Disposition == null)
            {
                // can't close without disposition - skip
                continue;
            }

            ncr.Status = NcrStatus.Closed;
            ncr.ClosedAt = DateTime.UtcNow;
            ncr.ClosedBy = "inspection-service";
            ncr.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(context.CancellationToken);

            var resolutionTime = ncr.ClosedAt.Value - ncr.CreatedAt;

            await _publisher.Publish(new NcrClosed
            {
                NcrId = ncr.Id,
                Disposition = ncr.Disposition.Value,
                ResolutionTime = resolutionTime,
                ClosedBy = ncr.ClosedBy!
            });
        }
    }
}

