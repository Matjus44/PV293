using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Common;
using ProductService.Api.Application.Dtos;
using ProductService.Api.Domain.Common;

namespace ProductService.Api.Application.Features.Rules.GetCurrentRule;

public sealed class Handler
{
    private readonly IProductRepository _repo;

    public Handler(IProductRepository repo) => _repo = repo;

    public async Task<Result<Response>> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct);
        
        if (product is null)
            return Result.Failure<Response>(ProductErrors.NotFound(cmd.ProductId));

        var parameter = product.Parameters.FirstOrDefault(p => p.Id == cmd.ParameterId && p.DeletedAtUtc is null);
        
        if (parameter is null)
            return Result.Failure<Response>(ParameterErrors.NotFoundInProduct(cmd.ProductId, cmd.ParameterId));

        if (parameter.CurrentRuleVersionId is not Guid currentId)
            return Result.Failure<Response>(RuleErrors.NoCurrentRule(cmd.ParameterId));

        var rule = parameter.RuleVersions.FirstOrDefault(v => v.Id == currentId);
        
        if (rule is null)
            return Result.Failure<Response>(RuleErrors.CurrentRuleNotFound(currentId));

        return Result.Success(new Response(
            new RuleDto(
                RuleVersionId: rule.Id,
                Version: rule.Version,
                RuleType: rule.RuleType,
                MinValue: rule.MinValue,
                MaxValue: rule.MaxValue,
                ExpectedValue: rule.ExpectedValue,
                Tolerance: rule.Tolerance,
                AllowedValues: rule.AllowedValues,
                ValidFromUtc: rule.ValidFromUtc,
                ValidToUtc: rule.ValidToUtc
            )
        ));
    }
}