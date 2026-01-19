using ProductService.Api.Application.Abstractions;

namespace ProductService.Api.Infrastructure.UnitOfWork; 

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly ProductDbContext _db;

    public EfUnitOfWork(ProductDbContext db) => _db = db;

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}