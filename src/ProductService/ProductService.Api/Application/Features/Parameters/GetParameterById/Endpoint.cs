using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Parameters.GetParameterById;

[ApiController]
[Route("api/products/{productId:guid}/parameters")]
public sealed class Endpoint : ControllerBase
{
    [HttpGet("{parameterId:guid}")]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(productId, parameterId), ct);
        return Ok(result);
    }
}