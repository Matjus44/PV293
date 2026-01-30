using ProductService.Api.Domain.Common;

namespace ProductService.Api.Application.Common;

/// <summary>
/// Defines domain-specific errors for Parameters.
/// </summary>
public static class ParameterErrors
{
    public static Error NotFound(Guid parameterId) => 
        Error.NotFound("Parameter", parameterId);
    
    public static Error NotFoundInProduct(Guid productId, Guid parameterId) => 
        Error.NotFound($"Parameter '{parameterId}' not found in product '{productId}'.");
    
    public static Error NameAlreadyExists(string name) => 
        Error.Conflict($"Parameter with name '{name}' already exists.");
    
    public static Error InvalidName() => 
        Error.Validation("Parameter name cannot be empty.");
}
