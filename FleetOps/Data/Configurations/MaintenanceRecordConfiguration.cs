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
            table.HasCheckConstraint("CK_MaintenanceRecord_CompletionDate",
                "[CompletionDate] IS NULL OR [CompletionDate] >= [ScheduledDate]");
        });

        builder.HasKey(r => r.MaintenanceRecordId);

        builder.Property(r => r.MaintenanceType).HasConversion<string>().HasMaxLength(50).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(500);
        builder.Property(r => r.ScheduledDate).HasColumnType("date");
        builder.Property(r => r.CompletionDate).HasColumnType("date");
        builder.Property(r => r.Cost).HasPrecision(10, 2);
        builder.Property(r => r.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");

        // One vehicle has many maintenance records. Deleting a vehicle deletes its records.
        builder.HasOne(r => r.Vehicle)
               .WithMany(v => v.MaintenanceRecords)
               .HasForeignKey(r => r.VehicleId)
               .OnDelete(DeleteBehavior.Cascade);

        // A provider with history cannot be deleted (deactivate it with IsActive instead).
        builder.HasOne(r => r.Provider)
               .WithMany(p => p.MaintenanceRecords)
               .HasForeignKey(r => r.ProviderId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.Status, r.ScheduledDate });
        builder.HasIndex(r => r.VehicleId);
    }
}