namespace ProductService.Api.Features.Common;

public sealed record ProductDto(
    Guid Id,
    string Name,
    string Code,
    string? Description
);
