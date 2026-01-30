using ProductService.Api.Application.Dtos;
using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Features.Rules.GetCurrentRule;

public sealed record Response(RuleDto Rule);