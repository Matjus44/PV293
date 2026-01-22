using Microsoft.AspNetCore.Mvc;

namespace ProductService.Api.Application.Features.Rules.UpsertRule;

[ApiController]
[Route("api/products/{productId:guid}/parameters/{parameterId:guid}/rules")]
public class Endpoint : ControllerBase 
{
    // Upsert quality rule: creates first rule version if none exists,
    [HttpPut]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> Upsert(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromBody] Request request,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new Command(
                productId,
                parameterId,
                request.RuleType,
                request.MinValue,
                request.MaxValue,
                request.ExpectedValue,
                request.Tolerance,
                request.AllowedValues
            ),
            ct
        );

        return Ok(new
        {
            result.ProductId,
            result.ParameterId,
            result.RuleVersionId,
            result.Version
        });
    }
}