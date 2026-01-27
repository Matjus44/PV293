using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EquipmentService.Api.Domain.Entities;

namespace EquipmentService.Api.Infrastructure.Configurations;

public class CalibrationRecordConfiguration : IEntityTypeConfiguration<CalibrationRecord>
{
    public void Configure(EntityTypeBuilder<CalibrationRecord> builder)
    {
        builder.ToTable("calibration_records");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id");

        builder.Property(e => e.EquipmentId)
            .HasColumnName("equipment_id")
            .IsRequired();

        builder.Property(e => e.CalibratedAt)
            .HasColumnName("calibrated_at")
            .IsRequired();

        builder.Property(e => e.CalibratedBy)
            .HasColumnName("calibrated_by")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(e => e.ValidUntil)
            .HasColumnName("valid_until")
            .IsRequired();

        builder.Property(e => e.CertificateReference)
            .HasColumnName("certificate_reference")
            .HasMaxLength(255);

        builder.Property(e => e.Notes)
            .HasColumnName("notes");

        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();
    }
}