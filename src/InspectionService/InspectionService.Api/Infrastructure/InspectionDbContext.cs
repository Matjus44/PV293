using Microsoft.EntityFrameworkCore;

namespace InspectionService.Api.Infrastructure;

public class InspectionDbContext : DbContext
{
    public InspectionDbContext(DbContextOptions<InspectionDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("inspection");
        base.OnModelCreating(modelBuilder);
    }
}
