using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Products.GetProductById;

[ApiController]
[Route("api/products")]
public sealed class Endpoint : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(id), ct);
        if (result is null) return NotFound();

        return Ok(result);
    }
}