using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Parameters.AddParameter;

[ApiController]
[Route("api/products/{productId:guid}")]
public sealed class Endpoint : ControllerBase
{
    [HttpPost("parameters")]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddParameter(
        [FromRoute] Guid productId,
        [FromBody] Request request,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new Command(productId, request.Name, request.Unit, request.DataType),
            ct
        );

        return Created($"/api/products/{result.ProductId}/parameters/{result.ParameterId}", new
        {
            productId = result.ProductId,
            parameterId = result.ParameterId
        });
    }
}