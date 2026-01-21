using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Products.CreateProduct;

[ApiController]
[Route("api/products")]
public sealed class Endpoint : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(Response), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        [FromBody] Request request,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new Command(request.Name, request.Code, request.Description),
            ct
        );

        return StatusCode(StatusCodes.Status201Created, result);
    }
}