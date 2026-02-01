using ProductService.Api.Features.Common;
using Shared.Contracts.Enums;

namespace ProductService.Api.Features.Rules.GetCurrentRule;

public sealed record Response(RuleDto Rule);