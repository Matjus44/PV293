using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Products.GetProductDetail;

[ApiController]
[Route("api/products")]
public sealed class Endpoint : ControllerBase
{
    [HttpGet("{id:guid}/details")]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDetail(
        [FromRoute] Guid id,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(id), ct);
        return Ok(result);
    }
}