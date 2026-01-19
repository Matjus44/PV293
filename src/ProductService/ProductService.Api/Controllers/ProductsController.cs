using Microsoft.AspNetCore.Mvc;
using ProductService.Api.Application.Commands.Products;
using ProductService.Api.Application.Handlers.Products;
using ProductService.Api.Contracts.Dtos.Products;

namespace ProductService.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductRequest request,
        [FromServices] CreateProductCommandHandler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new CreateProductCommand(request.Name, request.Code, request.Description),
            ct
        );

        return CreatedAtAction(nameof(GetById), new { id = result.ProductId }, new { id = result.ProductId });
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        [FromServices] ProductService.Api.Application.Abstractions.IProductRepository repo,
        CancellationToken ct)
    {
        var product = await repo.GetByIdAsync(id, includeChildren: false, ct);
        if (product is null) return NotFound();

        return Ok(new ProductResponse(product.Id, product.Name, product.Code, product.Description));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateProductRequest request,
        [FromServices] UpdateProductCommandHandler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new UpdateProductCommand(id, request.Name, request.Code, request.Description),
            ct
        );

        return Ok(new { id = result.ProductId });
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        [FromRoute] Guid id,
        [FromServices] DeleteProductCommandHandler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(new DeleteProductCommand(id), ct);
        return Ok(new { id = result.ProductId });
    }
}
