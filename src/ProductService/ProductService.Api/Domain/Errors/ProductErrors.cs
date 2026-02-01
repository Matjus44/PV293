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

    public static Error NotFound(Guid productId) =>
        Error.NotFound("Product.NotFound", $"Product with ID '{productId}' was not found.");

    public static Error CodeAlreadyExists(string code) =>
        Error.Conflict("Product.CodeAlreadyExists", $"Product with code '{code}' already exists.");
}
