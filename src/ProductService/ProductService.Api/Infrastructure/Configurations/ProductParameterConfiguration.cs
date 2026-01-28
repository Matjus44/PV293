using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductService.Api.Domain.Entities;

namespace ProductService.Api.Infrastructure.Configurations;

public class ProductParameterConfiguration : IEntityTypeConfiguration<ProductParameter>
{
    public void Configure(EntityTypeBuilder<ProductParameter> builder)
    {
        builder.ToTable("parameters");

        builder.HasKey(x => x.Id);

        // app-generated Guid
        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.ProductId)
            .IsRequired();

        builder.HasIndex(x => x.ProductId);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Unit)
            .IsRequired()
            .HasMaxLength(50);

        // enum as int
        builder.Property(x => x.DataType)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        // never update CreatedAtUtc after insert
        builder.Property(x => x.CreatedAtUtc)
            .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

        // soft delete column
        builder.Property(x => x.DeletedAtUtc);

        // helpful indexes
        builder.HasIndex(x => x.DeletedAtUtc);
        builder.HasIndex(x => x.ProductId);

        builder.Property(x => x.CurrentRuleVersionId);

        // 1 Parameter -> N RuleVersions
        builder.HasMany(x => x.RuleVersions)
            .WithOne()
            .HasForeignKey(r => r.ParameterId)
            .OnDelete(DeleteBehavior.Cascade);

        // CurrentRuleVersionId -> QualityRuleVersion (restricted FK)
        builder.HasOne<QualityRuleVersion>()
            .WithMany()
            .HasForeignKey(x => x.CurrentRuleVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.RuleVersions)
            .HasField("_ruleVersions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
