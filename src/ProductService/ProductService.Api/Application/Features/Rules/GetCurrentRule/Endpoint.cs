using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Rules.GetCurrentRule;

[ApiController]
[Route("api/products/{productId:guid}/parameters/{parameterId:guid}/rules")]
public sealed class Endpoint : ControllerBase
{
    [HttpGet("current")]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrent(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(productId, parameterId), ct);
        return Ok(result);
    }
}