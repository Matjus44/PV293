namespace ProductService.Api.Domain.Common;


public sealed record Error(string Code, string Description, ErrorType Type = ErrorType.Failure)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.None);
    
    public static Error NotFound(string code, string description) => 
        new(code, description, ErrorType.NotFound);
    
    public static Error Validation(string code, string description) => 
        new(code, description, ErrorType.Validation);
    
    public static Error Conflict(string code, string description) => 
        new(code, description, ErrorType.Conflict);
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
