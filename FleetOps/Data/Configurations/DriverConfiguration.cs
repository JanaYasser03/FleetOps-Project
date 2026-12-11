using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class DriverConfiguration : IEntityTypeConfiguration<Driver>
{
    public void Configure(EntityTypeBuilder<Driver> builder)
    {
        builder.ToTable("Driver");

        builder.HasKey(d => d.DriverId);

        builder.Property(d => d.ApplicationUserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(d => d.FullName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(d => d.PhoneNumber)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(d => d.Email)
            .HasMaxLength(256);

        builder.Property(d => d.LicenseNumber)
            .IsRequired()
            .HasMaxLength(80);

        builder.HasIndex(d => d.LicenseNumber)
            .IsUnique();

        builder.Property(d => d.LicenseExpiryDate)
            .HasColumnType("date");

        builder.Property(d => d.EmploymentStatus)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(d => d.CreatedAt)
            .HasColumnType("datetime2")
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(d => d.ApplicationUser)
            .WithOne()
            .HasForeignKey<Driver>(d => d.ApplicationUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
