using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Application.Extensions;

namespace ProductService.Api.Application.Features.Products.GetProductDetail;

[ApiController]
[Route("api/products")]
[Tags("Products")]
public sealed class GetProductDetailEndpoint : ControllerBase
{
    [HttpGet("{id:guid}/details")]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDetail(
        [FromRoute] Guid id,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(id), ct);
        return result.ToActionResult();
    }
}