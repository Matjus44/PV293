using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Infrastructure.Extensions;

namespace ProductService.Api.Features.Parameters.GetParameterById;

[ApiController]
[Route("api/products/{productId:guid}/parameters")]
[Tags("Parameters")]
public sealed class GetParameterByIdEndpoint : ControllerBase
{
    [HttpGet("{parameterId:guid}")]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(productId, parameterId), ct);
        return result.ToActionResult();
    }
}
