using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductService.Api.Domain.Entities;

namespace ProductService.Api.Infrastructure.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");

        builder.HasKey(x => x.Id);

        // app-generated Guid
        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Code)
            .IsRequired()
            .HasMaxLength(64);

        builder.HasIndex(x => x.Code)
            .IsUnique();

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        // never update CreatedAtUtc after insert
        builder.Property(x => x.CreatedAtUtc)
            .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

        builder.Property(x => x.DeletedAtUtc);

        // 1 Product -> N Parameters
        builder.HasMany(x => x.Parameters)
            .WithOne()
            .HasForeignKey(p => p.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Parameters)
            .HasField("_parameters")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // optional: index for soft-delete filtering
        builder.HasIndex(x => x.DeletedAtUtc);
    }
}