using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Application.Extensions;
using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Features.Rules.UpdateRule;

public sealed record UpdateRuleRequest(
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
public sealed class UpdateRuleEndpoint : ControllerBase 
{
    [HttpPut]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromBody] UpdateRuleRequest request,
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

        return result.ToActionResult();
    }
}
