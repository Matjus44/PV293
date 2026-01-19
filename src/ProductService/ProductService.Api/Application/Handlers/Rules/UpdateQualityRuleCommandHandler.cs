using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Commands.Rules;
using ProductService.Api.Domain.Exceptions;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Handlers.Rules;

public sealed class UpdateQualityRuleCommandHandler
{
    private readonly IProductRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IEventBus _eventBus;

    public UpdateQualityRuleCommandHandler(IProductRepository repo, IUnitOfWork uow, IEventBus eventBus)
    {
        _repo = repo;
        _uow = uow;
        _eventBus = eventBus;
    }

    public async Task<UpdateQualityRuleResult> HandleAsync(UpdateQualityRuleCommand cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct)
                      ?? throw new NotFoundException($"Product '{cmd.ProductId}' not found.");

        var parameter = product.GetParameterOrThrow(cmd.ParameterId);

        var hadRuleBefore = parameter.CurrentRuleVersionId is not null;

        var rule = parameter.CreateOrUpdateRule(
            ruleType: cmd.RuleType,     // Shared.Contracts.Enums.RuleType
            minValue: cmd.MinValue,
            maxValue: cmd.MaxValue,
            expectedValue: cmd.ExpectedValue,
            tolerance: cmd.Tolerance,
            allowedValues: cmd.AllowedValues
        );

        await _uow.SaveChangesAsync(ct);

        if (!hadRuleBefore)
        {
            await _eventBus.PublishAsync(new QualityRuleCreated
            {
                ProductId = product.Id,
                ParameterId = parameter.Id,
                RuleVersionId = rule.Id,
                Version = rule.Version,
                RuleType = rule.RuleType, // Shared.Contracts.Enums.RuleType
                MinValue = rule.MinValue,
                MaxValue = rule.MaxValue,
                ExpectedValue = rule.ExpectedValue,
                Tolerance = rule.Tolerance,
                AllowedValues = rule.AllowedValues?.ToArray()
            }, ct);
        }
        else
        {
            await _eventBus.PublishAsync(new QualityRuleUpdated
            {
                ProductId = product.Id,
                ParameterId = parameter.Id,
                RuleVersionId = rule.Id,
                Version = rule.Version,
                RuleType = rule.RuleType, // Shared.Contracts.Enums.RuleType
                MinValue = rule.MinValue,
                MaxValue = rule.MaxValue,
                ExpectedValue = rule.ExpectedValue,
                Tolerance = rule.Tolerance,
                AllowedValues = rule.AllowedValues?.ToArray()
            }, ct);
        }

        return new UpdateQualityRuleResult(product.Id, parameter.Id, rule.Id, rule.Version);
    }
}
