using Microsoft.EntityFrameworkCore;

namespace NonConformanceService.Api.Infrastructure;

public class NcrDbContext : DbContext
{
    public NcrDbContext(DbContextOptions<NcrDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("ncr");
        base.OnModelCreating(modelBuilder);
    }
}
