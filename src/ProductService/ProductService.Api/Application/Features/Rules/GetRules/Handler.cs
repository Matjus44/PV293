using ProductService.Api.Application.Abstractions;
using ProductService.Api.Domain.Exceptions;

namespace ProductService.Api.Application.Features.Rules.GetRules;

public sealed class Handler
{
    private readonly IProductRepository _repo;

    public Handler(IProductRepository repo) => _repo = repo;

    public async Task<Response> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct)
                      ?? throw new NotFoundException($"Product '{cmd.ProductId}' not found.");

        var parameter = product.GetParameterOrThrow(cmd.ParameterId);

        var versions = parameter.RuleVersions
            .OrderByDescending(v => v.Version)
            .Select(v => new RuleVersionDto(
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

        return new Response(
            product.Id,
            parameter.Id,
            parameter.CurrentRuleVersionId,
            versions
        );
    }
}