using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using InspectionService.Api.Domain.Entities;

namespace InspectionService.Api.Infrastructure.Configurations;

public class CachedEquipmentStatusConfiguration : IEntityTypeConfiguration<CachedEquipmentStatus>
{
    public void Configure(EntityTypeBuilder<CachedEquipmentStatus> builder)
    {
        builder.ToTable("cached_equipment_status");

        builder.HasKey(x => x.EquipmentId);

        builder.Property(x => x.EquipmentId)
            .HasColumnName("equipment_id");

        builder.Property(x => x.Identifier)
            .HasColumnName("identifier")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasMaxLength(50)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(x => x.CalibrationValidUntil)
            .HasColumnName("calibration_valid_until");

        builder.Property(x => x.SyncedAt)
            .HasColumnName("synced_at")
            .IsRequired();
    }
}
