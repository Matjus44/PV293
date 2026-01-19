using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Application.Commands.Rules;
using ProductService.Api.Application.Handlers.Rules;
using ProductService.Api.Contracts.Dtos.Rules;

namespace ProductService.Api.Controllers;

[ApiController]
[Route("api/products/{productId:guid}/parameters/{parameterId:guid}/rule")]
public sealed class QualityRulesController : ControllerBase
{
    // Upsert quality rule: creates first rule version if none exists,
    [HttpPut]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> Upsert(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromBody] UpdateQualityRuleRequest request,
        [FromServices] UpdateQualityRuleCommandHandler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new UpdateQualityRuleCommand(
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

        return Ok(new
        {
            result.ProductId,
            result.ParameterId,
            result.RuleVersionId,
            result.Version
        });
    }
}