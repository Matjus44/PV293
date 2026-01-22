using ProductService.Api.Application.Abstractions;
using ProductService.Api.Domain.Exceptions;

namespace ProductService.Api.Application.Features.Rules.GetCurrentRule;

public sealed class Handler
{
    private readonly IProductRepository _repo;

    public Handler(IProductRepository repo) => _repo = repo;

    public async Task<Response> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct)
                      ?? throw new NotFoundException($"Product '{cmd.ProductId}' not found.");

        var parameter = product.GetParameterOrThrow(cmd.ParameterId);

        if (parameter.CurrentRuleVersionId is not Guid currentId)
            throw new NotFoundException("No current quality rule exists for this parameter.");

        var rule = parameter.RuleVersions.FirstOrDefault(v => v.Id == currentId);
        if (rule is null)
            throw new NotFoundException($"Current rule version '{currentId}' was not found.");

        return new Response(
            product.Id,
            parameter.Id,
            rule.Id,
            rule.Version,
            rule.RuleType,
            rule.MinValue,
            rule.MaxValue,
            rule.ExpectedValue,
            rule.Tolerance,
            rule.AllowedValues,
            rule.ValidFromUtc,
            rule.ValidToUtc
        );
    }
}