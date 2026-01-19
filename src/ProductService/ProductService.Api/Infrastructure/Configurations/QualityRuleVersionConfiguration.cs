using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ProductService.Api.Domain.Entities;

namespace ProductService.Api.Infrastructure.Configurations;

public class QualityRuleVersionConfiguration : IEntityTypeConfiguration<QualityRuleVersion>
{
    public void Configure(EntityTypeBuilder<QualityRuleVersion> builder)
    {
        builder.ToTable("quality_rule_versions");

        builder.HasKey(x => x.Id);

        // app-generated Guid (Id = Guid.NewGuid() v entite)
        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.ParameterId)
            .IsRequired();

        builder.HasIndex(x => x.ParameterId);

        builder.Property(x => x.Version)
            .IsRequired();

        builder.HasIndex(x => new { x.ParameterId, x.Version })
            .IsUnique();

        builder.Property(x => x.RuleType)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(x => x.MinValue).HasColumnType("numeric(18,6)");
        builder.Property(x => x.MaxValue).HasColumnType("numeric(18,6)");
        builder.Property(x => x.ExpectedValue).HasColumnType("numeric(18,6)");
        builder.Property(x => x.Tolerance).HasColumnType("numeric(18,6)");

        builder.Property(x => x.ValidFromUtc)
            .IsRequired();

        builder.Property(x => x.ValidToUtc);

        // AllowedValues: List<string>? -> json text
        var converter = new ValueConverter<List<string>?, string?>(
            v => v == null ? null : JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            v => string.IsNullOrWhiteSpace(v)
                ? null
                : JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null)
        );

        // ValueComparer is required so EF can detect changes correctly for List<string>
        var comparer = new ValueComparer<List<string>?>(
            (a, b) =>
                ReferenceEquals(a, b) ||
                (a != null && b != null && a.SequenceEqual(b)),
            v =>
                v == null ? 0 : v.Aggregate(0, (hash, item) => HashCode.Combine(hash, item)),
            v => v == null ? null : v.ToList()
        );

        builder.Property(x => x.AllowedValues)
            .HasConversion(converter)
            .HasColumnType("text")
            .Metadata.SetValueComparer(comparer);
    }
}
