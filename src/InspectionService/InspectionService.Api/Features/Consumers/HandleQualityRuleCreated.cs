using Microsoft.EntityFrameworkCore;
using MassTransit;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Infrastructure;
using Shared.Contracts.Events;

namespace InspectionService.Api.Features.Consumers;

public class HandleQualityRuleCreated : IConsumer<QualityRuleCreated>
{
    private readonly InspectionDbContext _context;
    private readonly ILogger<HandleQualityRuleCreated> _logger;

    public HandleQualityRuleCreated(InspectionDbContext context, ILogger<HandleQualityRuleCreated> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<QualityRuleCreated> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received QualityRuleCreated: ProductId={ProductId}, ParameterId={ParameterId}, Version={Version}",
            message.ProductId, message.ParameterId, message.Version);

        // Remove existing rule for this product/parameter if exists
        var existing = await _context.CachedQualityRules
            .FirstOrDefaultAsync(r => r.ProductId == message.ProductId && r.ParameterId == message.ParameterId);

        if (existing != null)
        {
            _context.CachedQualityRules.Remove(existing);
        }

        // Add new rule
        var cachedRule = new CachedQualityRule
        {
            Id = Guid.NewGuid(),
            ProductId = message.ProductId,
            ParameterId = message.ParameterId,
            ParameterName = "", // Will be updated when parameter info is available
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
        await _context.SaveChangesAsync();

        _logger.LogInformation("Cached quality rule for ProductId={ProductId}, ParameterId={ParameterId}",
            message.ProductId, message.ParameterId);
    }
}
