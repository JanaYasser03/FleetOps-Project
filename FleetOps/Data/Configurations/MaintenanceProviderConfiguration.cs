using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class MaintenanceProviderConfiguration : IEntityTypeConfiguration<MaintenanceProvider>
{
    public void Configure(EntityTypeBuilder<MaintenanceProvider> builder)
    {
        builder.ToTable("MaintenanceProvider");
        builder.HasKey(p => p.ProviderId);

        builder.Property(p => p.Name).IsRequired().HasMaxLength(150);
        builder.Property(p => p.ContactPerson).HasMaxLength(100);
        builder.Property(p => p.PhoneNumber).IsRequired().HasMaxLength(30);
        builder.Property(p => p.Email).HasMaxLength(256);
        builder.Property(p => p.Address).HasMaxLength(300);
        builder.Property(p => p.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(p => p.Name);
    }
}