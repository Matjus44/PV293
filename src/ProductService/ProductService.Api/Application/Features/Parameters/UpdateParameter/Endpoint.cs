using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Parameters.UpdateParameter;

[ApiController]
[Route("api/products/{productId:guid}/parameters")]
public sealed class Endpoint : ControllerBase
{
    [HttpPut("{parameterId:guid}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromBody] Request request,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new Command(productId, parameterId, request.Name, request.Unit, request.DataType),
            ct
        );

        return Ok(new { productId = result.ProductId, parameterId = result.ParameterId });
    }
}