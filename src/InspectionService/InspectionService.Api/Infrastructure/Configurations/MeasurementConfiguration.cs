using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using InspectionService.Api.Domain.Entities;

namespace InspectionService.Api.Infrastructure.Configurations;

public class MeasurementConfiguration : IEntityTypeConfiguration<Measurement>
{
    public void Configure(EntityTypeBuilder<Measurement> builder)
    {
        builder.ToTable("measurements");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.InspectionId)
            .HasColumnName("inspection_id")
            .IsRequired();

        builder.Property(x => x.ParameterId)
            .HasColumnName("parameter_id")
            .IsRequired();

        builder.Property(x => x.ParameterName)
            .HasColumnName("parameter_name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.MeasuredValue)
            .HasColumnName("measured_value")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.Passed)
            .HasColumnName("passed");

        builder.Property(x => x.DeviationNote)
            .HasColumnName("deviation_note")
            .HasMaxLength(1000);

        builder.HasIndex(x => x.ParameterId);
    }
}
