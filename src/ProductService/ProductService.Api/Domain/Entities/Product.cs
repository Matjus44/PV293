using ProductService.Api.Domain.Abstractions;
using ProductService.Api.Domain.Common;
using ProductService.Api.Domain.Errors;
using Shared.Contracts.Enums;

namespace ProductService.Api.Domain.Entities;

public sealed class Product : IEntity
{
    private Product() { } // EF

    private Product(string name, string code, string? description)
    {
        Id = Guid.NewGuid();
        Name = name.Trim();
        Code = code.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static Result<Product> Create(string name, string code, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<Product>(ProductErrors.NameRequired);
        
        if (string.IsNullOrWhiteSpace(code))
            return Result.Failure<Product>(ProductErrors.CodeRequired);

        return Result.Success(new Product(name, code, description));
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = null!;

    public string Code { get; private set; } = null!;

    public string? Description { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? DeletedAtUtc { get; private set; }

    private readonly List<ProductParameter> _parameters = new();
    public IReadOnlyCollection<ProductParameter> Parameters => _parameters.AsReadOnly();

    public Result Update(string name, string code, string? description)
    {
        var deletedCheck = EnsureNotDeleted();
        if (deletedCheck.IsFailure)
            return deletedCheck;

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(ProductErrors.NameRequired);
        
        if (string.IsNullOrWhiteSpace(code))
            return Result.Failure(ProductErrors.CodeRequired);

        Name = name.Trim();
        Code = code.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        
        return Result.Success();
    }

    public void SoftDelete()
    {
        if (DeletedAtUtc is not null) return;
        DeletedAtUtc = DateTime.UtcNow;
    }

    public Result<ProductParameter> AddParameter(string name, string unit, DataType dataType)
    {
        var deletedCheck = EnsureNotDeleted();
        if (deletedCheck.IsFailure)
            return Result.Failure<ProductParameter>(deletedCheck.Error);

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<ProductParameter>(ParameterErrors.NameRequired);
        
        if (string.IsNullOrWhiteSpace(unit))
            return Result.Failure<ProductParameter>(ParameterErrors.UnitRequired);

        var trimmedName = name.Trim();

        if (_parameters.Any(p => string.Equals(p.Name, trimmedName, StringComparison.OrdinalIgnoreCase)))
            return Result.Failure<ProductParameter>(ParameterErrors.AlreadyExists(trimmedName));

        var parameterResult = ProductParameter.Create(
            productId: Id,
            name: trimmedName,
            unit: unit.Trim(),
            dataType: dataType
        );

        if (parameterResult.IsFailure)
            return parameterResult;

        _parameters.Add(parameterResult.Value);
        return parameterResult;
    }

    public Result<ProductParameter> GetParameter(Guid parameterId)
    {
        var p = _parameters.FirstOrDefault(x => x.Id == parameterId && x.DeletedAtUtc is null);
        if (p is null)
            return Result.Failure<ProductParameter>(ParameterErrors.NotFound(parameterId));
        return Result.Success(p);
    }

    private Result EnsureNotDeleted()
    {
        if (DeletedAtUtc is not null)
            return Result.Failure(ProductErrors.CannotModifyDeleted);
        return Result.Success();
    }

    public Result RemoveParameter(Guid parameterId)
    {
        var deletedCheck = EnsureNotDeleted();
        if (deletedCheck.IsFailure)
            return deletedCheck;

        var p = _parameters.FirstOrDefault(x => x.Id == parameterId);
        if (p is null)
            return Result.Failure(ParameterErrors.NotFound(parameterId));

        p.SoftDelete();
        return Result.Success();
    }

}
