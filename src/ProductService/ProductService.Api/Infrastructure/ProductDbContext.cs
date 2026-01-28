using Microsoft.EntityFrameworkCore;
using ProductService.Api.Domain.Entities;

namespace ProductService.Api.Infrastructure;

public class ProductDbContext : DbContext
{
    public ProductDbContext(DbContextOptions<ProductDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductParameter> Parameters => Set<ProductParameter>();
    public DbSet<QualityRuleVersion> QualityRuleVersions => Set<QualityRuleVersion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("product");

        // apply entity configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProductDbContext).Assembly);

        // global soft-delete filter (Parameters)
        modelBuilder.Entity<ProductParameter>()
            .HasQueryFilter(p => p.DeletedAtUtc == null);
        
        modelBuilder.Entity<Product>()
            .HasQueryFilter(p => p.DeletedAtUtc == null);
    }
}