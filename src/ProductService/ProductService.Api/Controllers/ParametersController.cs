using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Application.Commands.Parameters;
using ProductService.Api.Application.Commands.Rules;
using ProductService.Api.Application.Handlers.Parameters;
using ProductService.Api.Application.Handlers.Rules;
using ProductService.Api.Contracts.Dtos.Parameters;
using ProductService.Api.Contracts.Dtos.Rules;

namespace ProductService.Api.Controllers;

[ApiController]
[Route("api/products/{productId:guid}")]
public sealed class ParametersController : ControllerBase
{
    [HttpPost("parameters")]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddParameter(
        [FromRoute] Guid productId,
        [FromBody] AddParameterRequest request,
        [FromServices] AddParameterCommandHandler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new AddParameterCommand(productId, request.Name, request.Unit, request.DataType),
            ct
        );

        return Created($"/api/products/{result.ProductId}/parameters/{result.ParameterId}", new
        {
            productId = result.ProductId,
            parameterId = result.ParameterId
        });
    }
}
