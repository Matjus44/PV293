using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Application.Extensions;
using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Features.Rules.CreateRule;

public sealed record CreateRuleRequest(
    RuleType RuleType,
    decimal? MinValue,
    decimal? MaxValue,
    decimal? ExpectedValue,
    decimal? Tolerance,
    string[]? AllowedValues
);

[ApiController]
[Route("api/products/{productId:guid}/parameters/{parameterId:guid}/rules")]
[Tags("Rules")]
public sealed class CreateRuleEndpoint : ControllerBase 
{
    [HttpPost]
    [ProducesResponseType(typeof(Response), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromBody] CreateRuleRequest request,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new Command(
                productId,
                parameterId,
                request.RuleType,
                request.MinValue,
                request.MaxValue,
                request.ExpectedValue,
                request.Tolerance,
                request.AllowedValues
            ),
            ct
        );

        return result.ToCreatedResult();
    }
}
