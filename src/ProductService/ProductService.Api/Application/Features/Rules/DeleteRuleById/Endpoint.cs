using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Rules.DeleteRuleById;

[ApiController]
[Route("api/products/{productId:guid}/parameters/{parameterId:guid}/rules")]
public sealed class Endpoint : ControllerBase
{
    [HttpDelete("{ruleVersionId:guid}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteById(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromRoute] Guid ruleVersionId,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new Command(productId, parameterId, ruleVersionId),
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