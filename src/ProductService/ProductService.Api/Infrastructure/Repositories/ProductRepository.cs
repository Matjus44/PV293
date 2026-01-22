using Microsoft.EntityFrameworkCore;
using ProductService.Api.Application.Abstractions;
using ProductService.Api.Domain.Entities;

namespace ProductService.Api.Infrastructure.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly ProductDbContext _db;

    public ProductRepository(ProductDbContext db) => _db = db;

    public void Add(Product product) => _db.Products.Add(product);

    public Task<bool> CodeExistsAsync(string code, Guid? excludeProductId = null, CancellationToken ct = default)
    {
        var q = _db.Products.AsQueryable();

        if (excludeProductId is Guid id)
            q = q.Where(p => p.Id != id);

        return q.AnyAsync(p => p.Code == code, ct);
    }

    public Task<Product?> GetByIdAsync(Guid productId, bool includeChildren, CancellationToken ct = default)
    {
        IQueryable<Product> q = _db.Products;

        if (includeChildren)
        {
            q = q
                .Include(p => p.Parameters)
                .ThenInclude(pp => pp.RuleVersions);
        }

        return q.FirstOrDefaultAsync(p => p.Id == productId, ct);
    }
    
    public async Task<IReadOnlyList<Product>> ListAsync(CancellationToken ct = default)
    {
        return await _db.Products
            .AsNoTracking()
            .ToListAsync(ct);
    }
}