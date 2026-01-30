namespace ProductService.Api.Application.Common;

/// <summary>
/// Represents an error with a code and description.
/// </summary>
public sealed record Error(string Code, string Description, ErrorType Type = ErrorType.Failure)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.None);
    
    // Common errors
    public static Error NotFound(string description) => 
        new("NotFound", description, ErrorType.NotFound);
    
    public static Error NotFound(string entity, object id) => 
        new("NotFound", $"{entity} with ID '{id}' was not found.", ErrorType.NotFound);
    
    public static Error Validation(string description) => 
        new("Validation", description, ErrorType.Validation);
    
    public static Error Conflict(string description) => 
        new("Conflict", description, ErrorType.Conflict);
    
    public static Error Unauthorized(string description = "Unauthorized access.") => 
        new("Unauthorized", description, ErrorType.Unauthorized);
    
    public static Error Forbidden(string description = "Access forbidden.") => 
        new("Forbidden", description, ErrorType.Forbidden);
    
    public static Error Problem(string description) => 
        new("Problem", description, ErrorType.Failure);
}

public enum ErrorType
{
    None = 0,
    Failure = 1,
    Validation = 2,
    NotFound = 3,
    Conflict = 4,
    Unauthorized = 5,
    Forbidden = 6
}
