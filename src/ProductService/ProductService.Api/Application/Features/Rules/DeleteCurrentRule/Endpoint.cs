using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Rules.DeleteCurrentRule;

[ApiController]
[Route("api/products/{productId:guid}/parameters/{parameterId:guid}/rules")]
public sealed class Endpoint : ControllerBase
{
    [HttpDelete]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCurrent(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(productId, parameterId), ct);

        return Ok(new
        {
            result.ProductId,
            result.ParameterId,
            result.DeletedRuleVersionId,
            result.DeletedVersion,
            result.NewCurrentRuleVersionId
        });
    }
}