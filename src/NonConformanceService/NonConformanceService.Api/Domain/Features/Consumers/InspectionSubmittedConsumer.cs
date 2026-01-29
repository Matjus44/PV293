using MassTransit;
using Microsoft.EntityFrameworkCore;
using NonConformanceService.Api.Infrastructure;
using Shared.Contracts.Events;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Domain.Features.Consumers;

public class InspectionSubmittedConsumer : IConsumer<InspectionSubmitted>
{
    private readonly NcrDbContext _db;

    public InspectionSubmittedConsumer(NcrDbContext db)
    {
        _db = db;
    }

    public async Task Consume(ConsumeContext<InspectionSubmitted> context)
    {
        var msg = context.Message;

        // Find an NCR that is awaiting verification for this product and does not yet have a ReInspectionId
        var ncr = await _db.NonConformanceReports
            .Where(n => n.Status == NcrStatus.VerificationRequired && n.ProductId == msg.ProductId && n.ReInspectionId == null)
            .OrderBy(n => n.CreatedAt)
            .FirstOrDefaultAsync(context.CancellationToken);

        if (ncr == null) return;

        ncr.ReInspectionId = msg.InspectionId;
        ncr.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(context.CancellationToken);
    }
}

