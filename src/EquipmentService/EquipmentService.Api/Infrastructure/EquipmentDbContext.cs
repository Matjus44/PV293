using Microsoft.EntityFrameworkCore;
using EquipmentService.Api.Domain.Entities;

namespace EquipmentService.Api.Infrastructure;

public class EquipmentDbContext : DbContext
{
    public EquipmentDbContext(DbContextOptions<EquipmentDbContext> options) : base(options) { }

    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<CalibrationRecord> CalibrationRecords => Set<CalibrationRecord>();
    public DbSet<MaintenanceEvent> MaintenanceEvents => Set<MaintenanceEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("equipment");

        // apply entity configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EquipmentDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
}