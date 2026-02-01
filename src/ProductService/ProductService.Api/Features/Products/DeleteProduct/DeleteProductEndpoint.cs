using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Infrastructure.Extensions;

namespace ProductService.Api.Features.Products.DeleteProduct;

[ApiController]
[Route("api/products")]
[Tags("Products")]
public sealed class DeleteProductEndpoint : ControllerBase
{
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        [FromRoute] Guid id,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(id), ct);
        return result.ToNoContentResult();
    }
}