using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Common;
using ProductService.Api.Domain.Common;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Features.Rules.UpsertRule;

public sealed class Handler
{
    private readonly IProductRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IEventBus _eventBus;
    private readonly ILogger<Handler> _logger;

    public Handler(IProductRepository repo, IUnitOfWork uow, IEventBus eventBus, ILogger<Handler> logger)
    {
        _repo = repo;
        _uow = uow;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<Result<Response>> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Upserting rule for parameter {ParameterId} in product {ProductId}", cmd.ParameterId, cmd.ProductId);
        
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct);
        
        if (product is null)
        {
            _logger.LogWarning("Product {ProductId} not found", cmd.ProductId);
            return Result.Failure<Response>(ProductErrors.NotFound(cmd.ProductId));
        }

        var parameterResult = product.GetParameter(cmd.ParameterId);
        
        if (parameterResult.IsFailure)
        {
            _logger.LogWarning("Parameter {ParameterId} not found in product {ProductId}", cmd.ParameterId, cmd.ProductId);
            return Result.Failure<Response>(ParameterErrors.NotFoundInProduct(cmd.ProductId, cmd.ParameterId));
        }

        var parameter = parameterResult.Value;
        var hadRuleBefore = parameter.CurrentRuleVersionId is not null;

        var ruleResult = parameter.CreateOrUpdateRule(
            ruleType: cmd.RuleType,
            minValue: cmd.MinValue,
            maxValue: cmd.MaxValue,
            expectedValue: cmd.ExpectedValue,
            tolerance: cmd.Tolerance,
            allowedValues: cmd.AllowedValues
        );

        if (ruleResult.IsFailure)
            return Result.Failure<Response>(ruleResult.Error);

        var rule = ruleResult.Value;

        await _uow.SaveChangesAsync(ct);

        if (!hadRuleBefore)
        {
            await _eventBus.PublishAsync(new QualityRuleCreated
            {
                ProductId = product.Id,
                ParameterId = parameter.Id,
                RuleVersionId = rule.Id,
                Version = rule.Version,
                RuleType = rule.RuleType,
                MinValue = rule.MinValue,
                MaxValue = rule.MaxValue,
                ExpectedValue = rule.ExpectedValue,
                Tolerance = rule.Tolerance,
                AllowedValues = rule.AllowedValues?.ToArray()
            }, ct);
            
            if (_logger.IsEnabled(LogLevel.Information))
                _logger.LogInformation("Created new rule {RuleVersionId} (version {Version}) for parameter {ParameterId}", 
                    rule.Id, rule.Version, parameter.Id);
        }
        else
        {
            await _eventBus.PublishAsync(new QualityRuleUpdated
            {
                ProductId = product.Id,
                ParameterId = parameter.Id,
                RuleVersionId = rule.Id,
                Version = rule.Version,
                RuleType = rule.RuleType,
                MinValue = rule.MinValue,
                MaxValue = rule.MaxValue,
                ExpectedValue = rule.ExpectedValue,
                Tolerance = rule.Tolerance,
                AllowedValues = rule.AllowedValues?.ToArray()
            }, ct);
            
            if (_logger.IsEnabled(LogLevel.Information))
                _logger.LogInformation("Updated rule to version {Version} (RuleVersionId: {RuleVersionId}) for parameter {ParameterId}", 
                    rule.Version, rule.Id, parameter.Id);
        }

        return Result.Success(new Response(product.Id, parameter.Id, rule.Id, rule.Version));
    }
}