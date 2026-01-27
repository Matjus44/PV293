using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EquipmentService.Api.Domain.Entities;
using Shared.Contracts.Enums;

namespace EquipmentService.Api.Infrastructure.Configurations;

public class EquipmentConfiguration : IEntityTypeConfiguration<Equipment>
{
    public void Configure(EntityTypeBuilder<Equipment> builder)
    {
        builder.ToTable("equipment");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id");

        builder.Property(e => e.Identifier)
            .HasColumnName("identifier")
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(e => e.Identifier)
            .IsUnique();

        builder.Property(e => e.Name)
            .HasColumnName("name")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(e => e.Type)
            .HasColumnName("type")
            .HasMaxLength(50)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(e => e.Location)
            .HasColumnName("location")
            .HasMaxLength(255);

        builder.Property(e => e.Status)
            .HasColumnName("status")
            .HasMaxLength(50)
            .HasConversion<string>()
            .HasDefaultValue(EquipmentStatus.Operational)
            .IsRequired();

        builder.Property(e => e.ConsecutiveFailureCount)
            .HasColumnName("consecutive_failure_count")
            .HasDefaultValue(0);

        builder.Property(e => e.CalibrationValidUntil)
            .HasColumnName("calibration_valid_until");

        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        builder.Property(e => e.IsDecommissioned)
            .HasColumnName("is_decommissioned")
            .HasDefaultValue(false);

        builder.Property(e => e.DecommissionedAt)
            .HasColumnName("decommissioned_at");

        builder.HasMany(e => e.CalibrationRecords)
            .WithOne(c => c.Equipment)
            .HasForeignKey(c => c.EquipmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.MaintenanceEvents)
            .WithOne(m => m.Equipment)
            .HasForeignKey(m => m.EquipmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}