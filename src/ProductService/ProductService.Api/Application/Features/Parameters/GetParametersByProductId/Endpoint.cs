using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Parameters.GetParametersByProductId;

[ApiController]
[Route("api/products/{productId:guid}/parameters")]
public sealed class Endpoint : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(
        [FromRoute] Guid productId,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(productId), ct);
        return Ok(result);
    }
}