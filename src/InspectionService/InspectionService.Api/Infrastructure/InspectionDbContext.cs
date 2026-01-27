using Microsoft.EntityFrameworkCore;
using InspectionService.Api.Domain.Entities;

namespace InspectionService.Api.Infrastructure;

public class InspectionDbContext : DbContext
{
    public InspectionDbContext(DbContextOptions<InspectionDbContext> options) : base(options)
    {
    }

    public DbSet<Inspection> Inspections => Set<Inspection>();
    public DbSet<Measurement> Measurements => Set<Measurement>();
    public DbSet<CachedQualityRule> CachedQualityRules => Set<CachedQualityRule>();
    public DbSet<CachedEquipmentStatus> CachedEquipmentStatuses => Set<CachedEquipmentStatus>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("inspection");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InspectionDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
