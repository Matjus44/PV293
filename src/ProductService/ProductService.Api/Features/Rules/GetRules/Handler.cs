using ProductService.Api.Domain.Abstractions;
using ProductService.Api.Features.Common;
using ProductService.Api.Domain.Errors;
using ProductService.Api.Domain.Common;

namespace ProductService.Api.Features.Rules.GetRules;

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

        var versions = parameter.RuleVersions
            .OrderByDescending(v => v.Version)
            .Select(v => new RuleDto(
                v.Id,
                v.Version,
                v.RuleType,
                v.MinValue,
                v.MaxValue,
                v.ExpectedValue,
                v.Tolerance,
                v.AllowedValues,
                v.ValidFromUtc,
                v.ValidToUtc
            ))
            .ToList();

        return Result.Success(new Response(
            product.Id,
            parameter.Id,
            parameter.CurrentRuleVersionId,
            versions
        ));
    }
}