using Microsoft.EntityFrameworkCore;

namespace ProductService.Api.Infrastructure;

public class ProductDbContext : DbContext
{
    public ProductDbContext(DbContextOptions<ProductDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("product");
        base.OnModelCreating(modelBuilder);
    }
}
