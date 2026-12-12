using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class DriverComplaintConfiguration : IEntityTypeConfiguration<DriverComplaint>
{
    public void Configure(EntityTypeBuilder<DriverComplaint> builder)
    {
        builder.ToTable("DriverComplaint");
        builder.HasKey(x => x.ComplaintId);

        builder.Property(x => x.IssueType).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Severity).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Description).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.ResolutionNotes).HasMaxLength(1000);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(x => x.Driver).WithMany()
            .HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Vehicle).WithMany()
            .HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.Status, x.CreatedAt });
    }
}
