using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class MaintenanceRecordConfiguration : IEntityTypeConfiguration<MaintenanceRecord>
{
    public void Configure(EntityTypeBuilder<MaintenanceRecord> builder)
    {
        builder.ToTable("MaintenanceRecord", table =>
        {
            table.HasCheckConstraint("CK_MaintenanceRecord_Cost", "[Cost] >= 0");
        });

        builder.HasKey(m => m.MaintenanceId);

        builder.Property(m => m.MaintenanceType).IsRequired().HasMaxLength(100);
        builder.Property(m => m.Description).HasMaxLength(1000);
        builder.Property(m => m.ScheduledDate).HasColumnType("date");
        builder.Property(m => m.CompletedDate).HasColumnType("date");
        builder.Property(m => m.NextMaintenanceDate).HasColumnType("date");
        builder.Property(m => m.Cost).HasPrecision(10, 2);
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(30);

        builder.HasOne(m => m.Vehicle)
               .WithMany()
               .HasForeignKey(m => m.VehicleId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.MaintenanceProvider)
               .WithMany(p => p.MaintenanceRecords)
               .HasForeignKey(m => m.MaintenanceProviderId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}