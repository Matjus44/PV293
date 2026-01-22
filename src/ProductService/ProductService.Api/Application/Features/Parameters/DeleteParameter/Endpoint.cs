using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Parameters.DeleteParameter;

[ApiController]
[Route("api/products/{productId:guid}/parameters")]
public sealed class Endpoint : ControllerBase
{
    [HttpDelete("{parameterId:guid}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(productId, parameterId), ct);

        return Ok(new { productId = result.ProductId, parameterId = result.ParameterId });
    }
}