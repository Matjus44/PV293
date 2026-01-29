using Microsoft.EntityFrameworkCore;
using Shared.Contracts.Enums;
using NonConformanceService.Api.Domain.Entities;

namespace NonConformanceService.Api.Infrastructure;

public class NcrDbContext : DbContext
{
    public NcrDbContext(DbContextOptions<NcrDbContext> options) : base(options)
    {
    }

    // Added DbSets for NCR entities
    public DbSet<NonConformanceReport> NonConformanceReports { get; set; } = null!;
    public DbSet<CorrectiveAction> CorrectiveActions { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("ncr");

        // Map NonConformanceReport
        modelBuilder.Entity<NonConformanceReport>(b =>
        {
            b.ToTable("non_conformance_reports");
            b.HasKey(x => x.Id);

            b.Property(x => x.Id).IsRequired().HasColumnName("id");
            b.Property(x => x.InspectionId).IsRequired().HasColumnName("inspection_id");
            b.Property(x => x.ProductId).IsRequired().HasColumnName("product_id");
            b.Property(x => x.Status).IsRequired().HasConversion<string>().HasColumnName("status");
            b.Property(x => x.AssignedTo).HasColumnName("assigned_to");
            b.Property(x => x.RootCause).HasColumnName("root_cause");
            b.Property(x => x.RootCauseCategory).HasConversion<string>().HasColumnName("root_cause_category");
            b.Property(x => x.Disposition).HasConversion<string>().HasColumnName("disposition");
            b.Property(x => x.DispositionApprovedBy).HasColumnName("disposition_approved_by");
            b.Property(x => x.DispositionApprovedAt).HasColumnName("disposition_approved_at");
            b.Property(x => x.ReInspectionId).HasColumnName("re_inspection_id");
            b.Property(x => x.CreatedAt).IsRequired().HasColumnName("created_at");
            b.Property(x => x.UpdatedAt).IsRequired().HasColumnName("updated_at");
            b.Property(x => x.ClosedAt).HasColumnName("closed_at");
            b.Property(x => x.ClosedBy).HasColumnName("closed_by");
            b.Property(x => x.Notes).HasColumnName("notes");

            b.HasMany(x => x.CorrectiveActions)
                .WithOne(x => x.Ncr)
                .HasForeignKey(x => x.NcrId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.Status).HasDatabaseName("idx_ncr_status");
            b.HasIndex(x => x.InspectionId).HasDatabaseName("idx_ncr_inspection");
            b.HasIndex(x => x.ProductId).HasDatabaseName("idx_ncr_product");
            b.HasIndex(x => x.RootCauseCategory).HasDatabaseName("idx_ncr_root_cause_category");
        });

        // Map CorrectiveAction
        modelBuilder.Entity<CorrectiveAction>(b =>
        {
            b.ToTable("corrective_actions");
            b.HasKey(x => x.Id);

            b.Property(x => x.Id).IsRequired().HasColumnName("id");
            b.Property(x => x.NcrId).IsRequired().HasColumnName("ncr_id");
            b.Property(x => x.Description).IsRequired().HasColumnName("description");
            b.Property(x => x.Type).IsRequired().HasConversion<string>().HasColumnName("type");
            b.Property(x => x.Status).IsRequired().HasConversion<string>().HasColumnName("status");
            b.Property(x => x.AssignedTo).IsRequired().HasColumnName("assigned_to");
            b.Property(x => x.DueDate).HasColumnName("due_date");
            b.Property(x => x.CompletedAt).HasColumnName("completed_at");
            b.Property(x => x.Notes).HasColumnName("notes");
            b.Property(x => x.CreatedAt).IsRequired().HasColumnName("created_at");
            b.Property(x => x.UpdatedAt).IsRequired().HasColumnName("updated_at");

            b.HasIndex(x => x.NcrId).HasDatabaseName("idx_corrective_actions_ncr");
        });

        base.OnModelCreating(modelBuilder);
    }
}
