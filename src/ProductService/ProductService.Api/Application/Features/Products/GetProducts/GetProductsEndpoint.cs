using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Products.GetProducts;

[ApiController]
[Route("api/products")]
[Tags("Products")]
public sealed class GetProductsEndpoint : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(), ct);
        return Ok(result);
    }
}