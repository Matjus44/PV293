using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Application.Extensions;

namespace ProductService.Api.Application.Features.Rules.DeleteRuleById;

[ApiController]
[Route("api/products/{productId:guid}/parameters/{parameterId:guid}/rules")]
[Tags("Rules")]
public sealed class DeleteRuleByIdEndpoint : ControllerBase
{
    [HttpDelete("{ruleVersionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteById(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromRoute] Guid ruleVersionId,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new Command(productId, parameterId, ruleVersionId),
            ct
        );

        return result.ToNoContentResult();
    }
}
