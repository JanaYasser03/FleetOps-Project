using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        // Table name and database rules (CHECK constraints) from the ERD.
        builder.ToTable("Vehicle", table =>
        {
            table.HasCheckConstraint("CK_Vehicle_Capacity", "[Capacity] > 0");
            table.HasCheckConstraint("CK_Vehicle_CurrentMileage", "[CurrentMileage] >= 0");
        });

        builder.HasKey(v => v.VehicleId);

        builder.Property(v => v.PlateNumber).IsRequired().HasMaxLength(30);
        builder.HasIndex(v => v.PlateNumber).IsUnique();   // UQ in the ERD

        builder.Property(v => v.Make).IsRequired().HasMaxLength(80);
        builder.Property(v => v.Model).IsRequired().HasMaxLength(80);
        builder.Property(v => v.Year).HasColumnType("smallint");

        builder.Property(v => v.Capacity).HasPrecision(10, 2);
        builder.Property(v => v.CurrentMileage).HasPrecision(12, 2);

        // Enums are saved as text, e.g. "Available".
        builder.Property(v => v.FuelType).HasConversion<string>().HasMaxLength(30);
        builder.Property(v => v.Status).HasConversion<string>().HasMaxLength(30);

        builder.Property(v => v.CreatedAt)
               .HasColumnType("datetime2")
               .HasDefaultValueSql("SYSUTCDATETIME()");
    }
}
