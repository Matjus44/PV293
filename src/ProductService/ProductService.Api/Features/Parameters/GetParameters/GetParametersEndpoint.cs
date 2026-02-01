using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Infrastructure.Extensions;

namespace ProductService.Api.Features.Parameters.GetParameters;

[ApiController]
[Route("api/products/{productId:guid}/parameters")]
[Tags("Parameters")]
public sealed class GetParametersEndpoint : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(
        [FromRoute] Guid productId,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(productId), ct);
        return result.ToActionResult();
    }
}
