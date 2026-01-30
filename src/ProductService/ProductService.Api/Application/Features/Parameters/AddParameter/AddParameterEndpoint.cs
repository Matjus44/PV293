using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Application.Extensions;
using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Features.Parameters.AddParameter;

public sealed record AddParameterRequest(string Name, string Unit, DataType DataType);

[ApiController]
[Route("api/products/{productId:guid}/parameters")]
[Tags("Parameters")]
public sealed class AddParameterEndpoint : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(Response), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddParameter(
        [FromRoute] Guid productId,
        [FromBody] AddParameterRequest request,
        [FromServices] Handler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new Command(productId, request.Name, request.Unit, request.DataType),
            ct
        );

        return result.ToCreatedResult();
    }
}
