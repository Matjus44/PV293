using ProductService.Api.Domain.Abstractions;
using ProductService.Api.Domain.Exceptions;
using Shared.Contracts.Enums;

namespace ProductService.Api.Domain.Entities;

public class Product : IEntity
{
    private Product() { } // EF

    public Product(string name, string code, string? description = null)
    {
        SetName(name);
        SetCode(code);

        Id = Guid.NewGuid();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        CreatedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = null!;

    public string Code { get; private set; } = null!;

    public string? Description { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? DeletedAtUtc { get; private set; }

    private readonly List<ProductParameter> _parameters = new();
    public IReadOnlyCollection<ProductParameter> Parameters => _parameters.AsReadOnly();

    public void Update(string name, string code, string? description)
    {
        EnsureNotDeleted();
        SetName(name);
        SetCode(code);
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public void SoftDelete()
    {
        if (DeletedAtUtc is not null) return;
        DeletedAtUtc = DateTime.UtcNow;
    }

    public ProductParameter AddParameter(string name, string unit, DataType dataType)
    {
        EnsureNotDeleted();

        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Parameter name is required.");
        if (string.IsNullOrWhiteSpace(unit))
            throw new DomainException("Parameter unit is required.");

        var trimmedName = name.Trim();

        if (_parameters.Any(p => string.Equals(p.Name, trimmedName, StringComparison.OrdinalIgnoreCase)))
            throw new DomainException($"Parameter '{trimmedName}' already exists for this product.");

        var parameter = new ProductParameter(
            productId: Id,
            name: trimmedName,
            unit: unit.Trim(),
            dataType: dataType
        );

        _parameters.Add(parameter);
        return parameter;
    }

    public ProductParameter GetParameterOrThrow(Guid parameterId)
    {
        var p = _parameters.FirstOrDefault(x => x.Id == parameterId && x.DeletedAtUtc is null);
        if (p is null) throw new NotFoundException($"Parameter '{parameterId}' was not found.");
        return p;
    }

    private void EnsureNotDeleted()
    {
        if (DeletedAtUtc is not null)
            throw new DomainException("Cannot modify a deleted product.");
    }

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Product name is required.");

        Name = name.Trim();
    }

    private void SetCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Product code is required.");

        Code = code.Trim();
    }
    
    public void RemoveParameter(Guid parameterId)
    {
        EnsureNotDeleted();

        var p = _parameters.FirstOrDefault(x => x.Id == parameterId);
        if (p is null)
            throw new NotFoundException($"Parameter '{parameterId}' was not found.");

        p.SoftDelete();
    }

}
