using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class DeliveryConfiguration : IEntityTypeConfiguration<Delivery>
{
    public void Configure(EntityTypeBuilder<Delivery> builder)
    {
        builder.ToTable("Delivery");
        builder.HasKey(x => x.DeliveryId);
        builder.Property(x => x.PickupAddress).IsRequired().HasMaxLength(300);
        builder.Property(x => x.DurationHours).HasPrecision(6, 2);
        builder.Property(x => x.DeliveryAddress).IsRequired().HasMaxLength(300);
        builder.Property(x => x.RequiredCapacity).HasPrecision(10, 2);
        builder.Property(x => x.DistanceKm).HasPrecision(10, 2);
        builder.Property(x => x.Governorate).HasMaxLength(60);
        builder.Property(x => x.TotalPrice).HasPrecision(10, 2);
        builder.Property(x => x.Priority).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(x => x.Customer).WithMany(c => c.Deliveries)
            .HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CreatedByUser).WithMany()
            .HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.Status, x.ScheduledDate });
    }
}
