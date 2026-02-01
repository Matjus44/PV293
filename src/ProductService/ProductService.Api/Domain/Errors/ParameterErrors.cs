using ProductService.Api.Domain.Common;

namespace ProductService.Api.Domain.Errors;

public static class ParameterErrors
{
    public static readonly Error NameRequired =
        Error.Validation("Parameter.NameRequired", "Parameter name is required.");

    public static readonly Error UnitRequired =
        Error.Validation("Parameter.UnitRequired", "Parameter unit is required.");

    public static readonly Error ProductIdRequired =
        Error.Validation("Parameter.ProductIdRequired", "ProductId is required.");

    public static readonly Error CannotModifyDeleted =
        Error.Validation("Parameter.CannotModifyDeleted", "Cannot modify a deleted parameter.");

    public static Error AlreadyExists(string name) =>
        Error.Conflict("Parameter.AlreadyExists", $"Parameter '{name}' already exists for this product.");

    public static Error NotFound(Guid parameterId) =>
        Error.NotFound("Parameter.NotFound", $"Parameter with ID '{parameterId}' was not found.");

    public static Error NotFoundInProduct(Guid productId, Guid parameterId) =>
        Error.NotFound("Parameter.NotFoundInProduct", $"Parameter '{parameterId}' was not found in product '{productId}'.");
}
