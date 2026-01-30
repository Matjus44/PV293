namespace ProductService.Api.Application.Dtos;

public sealed record ProductDto(
    Guid Id,
    string Name,
    string Code,
    string? Description
    );