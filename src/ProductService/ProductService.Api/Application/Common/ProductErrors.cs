using ProductService.Api.Domain.Common;

namespace ProductService.Api.Application.Common;

/// <summary>
/// Defines domain-specific errors for the Product service.
/// </summary>
public static class ProductErrors
{
    public static Error NotFound(Guid productId) => 
        Error.NotFound("Product", productId);
    
    public static Error CodeAlreadyExists(string code) => 
        Error.Conflict($"Product with code '{code}' already exists.");
    
    public static Error InvalidName() => 
        Error.Validation("Product name cannot be empty.");
    
    public static Error InvalidCode() => 
        Error.Validation("Product code cannot be empty.");
    
    public static Error CodeTooLong(int maxLength) => 
        Error.Validation($"Product code cannot exceed {maxLength} characters.");
}
