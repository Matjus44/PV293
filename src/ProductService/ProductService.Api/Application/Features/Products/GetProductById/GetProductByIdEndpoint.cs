using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Application.Extensions;

namespace ProductService.Api.Application.Features.Products.GetProductById;

[ApiController]
[Route("api/products")]
[Tags("Products")]
public sealed class GetProductByIdEndpoint : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(id), ct);
        return result.ToActionResult();
    }
}