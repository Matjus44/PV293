using ProductService.Api.Application.Abstractions;
using ProductService.Api.Domain.Exceptions;

namespace ProductService.Api.Application.Features.Products.GetProductDetail;

public sealed class Handler
{
    private readonly IProductRepository _repo;

    public Handler(IProductRepository repo) => _repo = repo;

    public async Task<Response> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct)
                      ?? throw new NotFoundException($"Product '{cmd.ProductId}' not found.");

        var parameters = product.Parameters
            .Select(p => new ProductDetailParameterDto(
                ParameterId: p.Id,
                Name: p.Name,
                Unit: p.Unit,
                DataType: p.DataType,
                CurrentRuleVersionId: p.CurrentRuleVersionId,
                Rules: p.RuleVersions
                    .OrderByDescending(v => v.Version)
                    .Select(v => new ProductDetailRuleDto(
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

        return new Response(
            Id: product.Id,
            Name: product.Name,
            Code: product.Code,
            Description: product.Description,
            Parameters: parameters
        );
    }
}