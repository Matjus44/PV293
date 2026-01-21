using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Products.UpdateProduct;

[ApiController]
[Route("api/products")]
public class Endpoint : ControllerBase
{
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] Request request,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new Command(id, request.Name, request.Code, request.Description),
            ct
        );

        return Ok(new { id = result.ProductId });
    }
}