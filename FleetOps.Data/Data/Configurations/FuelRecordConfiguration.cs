using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class FuelRecordConfiguration : IEntityTypeConfiguration<FuelRecord>
{
    public void Configure(EntityTypeBuilder<FuelRecord> builder)
    {
        builder.HasKey(f => f.FuelRecordID);

        builder.Property(f => f.Quantity)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(f => f.Cost)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(f => f.FuelDate)
            .IsRequired();

        builder.Property(f => f.MileageAtRefuel)
            .IsRequired();

        builder.Property(f => f.FuelStation)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasOne(f => f.Vehicle)
            .WithMany()
            .HasForeignKey(f => f.VehicleID)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.Driver)
            .WithMany()
            .HasForeignKey(f => f.DriverID)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}

