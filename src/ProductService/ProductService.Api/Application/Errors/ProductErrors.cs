using ProductService.Api.Domain.Common;

namespace ProductService.Api.Application.Errors;

/// <summary>
/// Application-level errors for Product use-cases (not found, duplicates, etc.).
/// </summary>
public static class ProductErrors
{
    public static Error NotFound(Guid productId) => 
        Error.NotFound("Product.NotFound", $"Product with ID '{productId}' was not found.");
    
    public static Error CodeAlreadyExists(string code) => 
        Error.Conflict("Product.CodeAlreadyExists", $"Product with code '{code}' already exists.");
}
