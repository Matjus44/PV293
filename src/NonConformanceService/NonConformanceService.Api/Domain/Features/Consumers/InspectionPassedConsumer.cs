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

        // Match strictly: prefer explicit re-inspection id; only match by product when no ReInspectionId is set
        var candidates = await _db.NonConformanceReports
            .Where(n => n.Status == NcrStatus.VerificationRequired &&
                   (n.ReInspectionId == msg.InspectionId || (n.ReInspectionId == null && n.ProductId == msg.ProductId)))
            .ToListAsync(context.CancellationToken);

        var toPublish = new List<NcrClosed>();
        var now = DateTime.UtcNow;

        foreach (var ncr in candidates)
        {
            if (ncr.Disposition == null)
            {
                // can't close without disposition - skip
                continue;
            }

            ncr.Status = NcrStatus.Closed;
            ncr.ClosedAt = now;
            ncr.ClosedBy = "inspection-service";
            ncr.UpdatedAt = now;

            var resolutionTime = ncr.ClosedAt.Value - ncr.CreatedAt;

            toPublish.Add(new NcrClosed
            {
                NcrId = ncr.Id,
                Disposition = ncr.Disposition.Value,
                ResolutionTime = resolutionTime,
                ClosedBy = ncr.ClosedBy!
            });
        }

        if (toPublish.Count > 0)
        {
            // save all changes in one DB call
            await _db.SaveChangesAsync(context.CancellationToken);

            // publish events after successful save
            foreach (var ev in toPublish)
            {
                await _publisher.Publish(ev);
            }
        }
    }
}
