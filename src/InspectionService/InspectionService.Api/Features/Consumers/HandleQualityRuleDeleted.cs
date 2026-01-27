using Microsoft.EntityFrameworkCore;
using MassTransit;
using InspectionService.Api.Infrastructure;
using Shared.Contracts.Events;

namespace InspectionService.Api.Features.Consumers;

public class HandleQualityRuleDeleted : IConsumer<QualityRuleDeleted>
{
    private readonly InspectionDbContext _context;
    private readonly ILogger<HandleQualityRuleDeleted> _logger;

    public HandleQualityRuleDeleted(InspectionDbContext context, ILogger<HandleQualityRuleDeleted> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<QualityRuleDeleted> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received QualityRuleDeleted: ProductId={ProductId}, ParameterId={ParameterId}",
            message.ProductId, message.ParameterId);

        // If there's a new current rule version, update to that
        if (message.NewCurrentRuleVersionId.HasValue)
        {
            // The new rule version will come through QualityRuleUpdated event
            _logger.LogInformation(
                "Rule deleted but new version {NewVersionId} will be set as current",
                message.NewCurrentRuleVersionId);
            return;
        }

        // Otherwise, remove the cached rule entirely
        var existing = await _context.CachedQualityRules
            .FirstOrDefaultAsync(r => r.ProductId == message.ProductId && r.ParameterId == message.ParameterId);

        if (existing != null)
        {
            _context.CachedQualityRules.Remove(existing);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Removed cached quality rule for ProductId={ProductId}, ParameterId={ParameterId}",
                message.ProductId, message.ParameterId);
        }
    }
}
