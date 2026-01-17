using Microsoft.EntityFrameworkCore;

namespace EquipmentService.Api.Infrastructure;

public class EquipmentDbContext : DbContext
{
    public EquipmentDbContext(DbContextOptions<EquipmentDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("equipment");
        base.OnModelCreating(modelBuilder);
    }
}
