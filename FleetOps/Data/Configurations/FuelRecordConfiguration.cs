using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class FuelRecordConfiguration : IEntityTypeConfiguration<FuelRecord>
{
    public void Configure(EntityTypeBuilder<FuelRecord> builder)
    {
        builder.ToTable("FuelRecord", table =>
        {
            table.HasCheckConstraint("CK_FuelRecord_Quantity", "[Quantity] > 0");
            table.HasCheckConstraint("CK_FuelRecord_Cost", "[Cost] >= 0");
            table.HasCheckConstraint("CK_FuelRecord_MileageAtRefuel", "[MileageAtRefuel] >= 0");
        });

        builder.HasKey(f => f.FuelRecordId);

        builder.Property(f => f.FuelDate).HasColumnType("date");
        builder.Property(f => f.Quantity).HasPrecision(10, 2);
        builder.Property(f => f.Cost).HasPrecision(10, 2);
        builder.Property(f => f.MileageAtRefuel).HasPrecision(12, 2);
        builder.Property(f => f.FuelStation).HasMaxLength(150);

        builder.HasOne(f => f.Vehicle)
               .WithMany()
               .HasForeignKey(f => f.VehicleId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.Driver)
               .WithMany()
               .HasForeignKey(f => f.DriverId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}