using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Application.Extensions;
using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Features.Parameters.UpdateParameter;

public sealed record UpdateParameterRequest(string Name, string Unit, DataType DataType);

[ApiController]
[Route("api/products/{productId:guid}/parameters")]
[Tags("Parameters")]
public sealed class UpdateParameterEndpoint : ControllerBase
{
    [HttpPut("{parameterId:guid}")]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid productId,
        [FromRoute] Guid parameterId,
        [FromBody] UpdateParameterRequest request,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new Command(productId, parameterId, request.Name, request.Unit, request.DataType),
            ct
        );

        return result.ToActionResult();
    }
}
