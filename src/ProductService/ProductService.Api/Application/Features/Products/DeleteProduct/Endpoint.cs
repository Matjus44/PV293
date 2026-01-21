using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Products.DeleteProduct;

[ApiController]
[Route("api/products")]
public class Endpoint : ControllerBase
{
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        [FromRoute] Guid id,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(id), ct);
        return Ok(new { id = result.ProductId });
    }
}