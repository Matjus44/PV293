using ProductService.Api.Domain.Entities;

namespace ProductService.Api.Application.Abstractions;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid productId, bool includeChildren, CancellationToken ct = default);

    Task<bool> CodeExistsAsync(string code, Guid? excludeProductId = null, CancellationToken ct = default);
    
    Task<IReadOnlyList<Product>> ListAsync(CancellationToken ct = default);

    void Add(Product product);
}