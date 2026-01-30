using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Application.Extensions;

namespace ProductService.Api.Application.Features.Products.UpdateProduct;

public sealed record UpdateProductRequest(string Name, string Code, string? Description);

[ApiController]
[Route("api/products")]
[Tags("Products")]
public sealed class UpdateProductEndpoint : ControllerBase
{
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateProductRequest request,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new Command(id, request.Name, request.Code, request.Description),
            ct
        );

        return result.ToActionResult();
    }
}