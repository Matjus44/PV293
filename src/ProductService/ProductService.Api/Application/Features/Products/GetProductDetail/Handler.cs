using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Dtos;
using ProductService.Api.Application.Errors;
using ProductService.Api.Domain.Common;

namespace ProductService.Api.Application.Features.Products.GetProductDetail;

public sealed class Handler
{
    private readonly IProductRepository _repo;

    public Handler(IProductRepository repo) => _repo = repo;

    public async Task<Result<Response>> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct);
        
        if (product is null)
            return Result.Failure<Response>(ProductErrors.NotFound(cmd.ProductId));

        var parameters = product.Parameters
            .Select(p => new ProductDetailParameterDto(
                ParameterId: p.Id,
                Name: p.Name,
                Unit: p.Unit,
                DataType: p.DataType,
                CurrentRuleVersionId: p.CurrentRuleVersionId,
                Rules: p.RuleVersions
                    .OrderByDescending(v => v.Version)
                    .Select(v => new RuleDto(
                        RuleVersionId: v.Id,
                        Version: v.Version,
                        RuleType: v.RuleType,
                        MinValue: v.MinValue,
                        MaxValue: v.MaxValue,
                        ExpectedValue: v.ExpectedValue,
                        Tolerance: v.Tolerance,
                        AllowedValues: v.AllowedValues,
                        ValidFromUtc: v.ValidFromUtc,
                        ValidToUtc: v.ValidToUtc
                    ))
                    .ToList()
            ))
            .ToList();

        return Result.Success(new Response(
            Id: product.Id,
            Name: product.Name,
            Code: product.Code,
            Description: product.Description,
            Parameters: parameters
        ));
    }
}