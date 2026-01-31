using ProductService.Api.Domain.Common;

namespace ProductService.Api.Application.Errors;

/// <summary>
/// Application-level errors for Parameter use-cases (not found, etc.).
/// </summary>
public static class ParameterErrors
{
    public static Error NotFound(Guid parameterId) => 
        Error.NotFound("Parameter.NotFound", $"Parameter with ID '{parameterId}' was not found.");
    
    public static Error NotFoundInProduct(Guid productId, Guid parameterId) => 
        Error.NotFound("Parameter.NotFoundInProduct", $"Parameter '{parameterId}' was not found in product '{productId}'.");
}
