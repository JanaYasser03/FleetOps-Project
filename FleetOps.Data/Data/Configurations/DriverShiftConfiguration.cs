using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class DriverShiftConfiguration : IEntityTypeConfiguration<DriverShift>
{
    public void Configure(EntityTypeBuilder<DriverShift> builder)
    {
        builder.ToTable("DriverShift", table =>
        {
            table.HasCheckConstraint("CK_DriverShift_EndTime", "[EndTime] > [StartTime]");
        });

        builder.HasKey(s => s.ShiftId);

        builder.Property(s => s.StartTime).HasColumnType("datetime2");
        builder.Property(s => s.EndTime).HasColumnType("datetime2");
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(30);

        // One driver has many shifts. Deleting a driver deletes the driver's shifts.
        builder.HasOne(s => s.Driver)
               .WithMany(d => d.Shifts)
               .HasForeignKey(s => s.DriverId)
               .OnDelete(DeleteBehavior.Cascade);

        // Speeds up "is this driver on shift at this time?" queries.
        builder.HasIndex(s => new { s.DriverId, s.StartTime });
    }
}
