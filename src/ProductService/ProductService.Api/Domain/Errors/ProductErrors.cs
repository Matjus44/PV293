using ProductService.Api.Domain.Common;

namespace ProductService.Api.Domain.Errors;

public static class ProductErrors
{
    public static readonly Error NameRequired = 
        Error.Validation("Product.NameRequired", "Product name is required.");
    
    public static readonly Error CodeRequired = 
        Error.Validation("Product.CodeRequired", "Product code is required.");
    
    public static readonly Error CannotModifyDeleted = 
        Error.Validation("Product.CannotModifyDeleted", "Cannot modify a deleted product.");
}
