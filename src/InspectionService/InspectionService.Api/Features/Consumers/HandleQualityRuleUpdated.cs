using Microsoft.EntityFrameworkCore;
using MassTransit;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Infrastructure;
using Shared.Contracts.Events;

namespace InspectionService.Api.Features.Consumers;

public class HandleQualityRuleUpdated : IConsumer<QualityRuleUpdated>
{
    private readonly InspectionDbContext _context;
    private readonly ILogger<HandleQualityRuleUpdated> _logger;

    public HandleQualityRuleUpdated(InspectionDbContext context, ILogger<HandleQualityRuleUpdated> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<QualityRuleUpdated> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received QualityRuleUpdated: ProductId={ProductId}, ParameterId={ParameterId}, Version={Version}",
            message.ProductId, message.ParameterId, message.Version);

        var existing = await _context.CachedQualityRules
            .FirstOrDefaultAsync(r => r.ProductId == message.ProductId && r.ParameterId == message.ParameterId);

        if (existing != null)
        {
            existing.RuleVersionId = message.RuleVersionId;
            existing.Version = message.Version;
            existing.RuleType = message.RuleType;
            existing.MinValue = message.MinValue;
            existing.MaxValue = message.MaxValue;
            existing.ExpectedValue = message.ExpectedValue;
            existing.Tolerance = message.Tolerance;
            existing.AllowedValues = message.AllowedValues;
            existing.SyncedAt = DateTime.UtcNow;
        }
        else
        {
            // Create new if not exists
            var cachedRule = new CachedQualityRule
            {
                Id = Guid.NewGuid(),
                ProductId = message.ProductId,
                ParameterId = message.ParameterId,
                ParameterName = "",
                RuleVersionId = message.RuleVersionId,
                Version = message.Version,
                RuleType = message.RuleType,
                MinValue = message.MinValue,
                MaxValue = message.MaxValue,
                ExpectedValue = message.ExpectedValue,
                Tolerance = message.Tolerance,
                AllowedValues = message.AllowedValues,
                SyncedAt = DateTime.UtcNow
            };

            _context.CachedQualityRules.Add(cachedRule);
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated cached quality rule for ProductId={ProductId}, ParameterId={ParameterId}",
            message.ProductId, message.ParameterId);
    }
}
