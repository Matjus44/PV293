using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Application.Extensions;

namespace ProductService.Api.Application.Features.Rules.GetRules;

[ApiController]
[Route("api/products/{productId:guid}/parameters/{parameterId:guid}/rules")]
[Tags("Rules")]
public sealed class GetRulesEndpoint : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new Command(productId, parameterId), ct);
        return result.ToActionResult();
    }
}
