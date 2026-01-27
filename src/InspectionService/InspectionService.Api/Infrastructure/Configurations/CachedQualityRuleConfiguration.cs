using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using InspectionService.Api.Domain.Entities;

namespace InspectionService.Api.Infrastructure.Configurations;

public class CachedQualityRuleConfiguration : IEntityTypeConfiguration<CachedQualityRule>
{
    public void Configure(EntityTypeBuilder<CachedQualityRule> builder)
    {
        builder.ToTable("cached_quality_rules");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.ProductId)
            .HasColumnName("product_id")
            .IsRequired();

        builder.Property(x => x.ParameterId)
            .HasColumnName("parameter_id")
            .IsRequired();

        builder.Property(x => x.ParameterName)
            .HasColumnName("parameter_name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.RuleVersionId)
            .HasColumnName("rule_version_id")
            .IsRequired();

        builder.Property(x => x.Version)
            .HasColumnName("version")
            .IsRequired();

        builder.Property(x => x.RuleType)
            .HasColumnName("rule_type")
            .HasMaxLength(50)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(x => x.MinValue)
            .HasColumnName("min_value")
            .HasPrecision(18, 6);

        builder.Property(x => x.MaxValue)
            .HasColumnName("max_value")
            .HasPrecision(18, 6);

        builder.Property(x => x.ExpectedValue)
            .HasColumnName("expected_value")
            .HasPrecision(18, 6);

        builder.Property(x => x.Tolerance)
            .HasColumnName("tolerance")
            .HasPrecision(18, 6);

        builder.Property(x => x.AllowedValues)
            .HasColumnName("allowed_values")
            .HasColumnType("text[]");

        builder.Property(x => x.SyncedAt)
            .HasColumnName("synced_at")
            .IsRequired();

        // Unique constraint: one active rule per product/parameter
        builder.HasIndex(x => new { x.ProductId, x.ParameterId })
            .IsUnique();
    }
}
