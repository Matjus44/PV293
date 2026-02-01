using ProductService.Api.Features.Common;

namespace ProductService.Api.Features.Products.GetProductDetail;

using Shared.Contracts.Enums;

public sealed record ProductDetailParameterDto(
    Guid ParameterId,
    string Name,
    string Unit,
    DataType DataType,
    Guid? CurrentRuleVersionId,
    IReadOnlyList<RuleDto> Rules
);
