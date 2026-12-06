using FleetOps.Models;
using Route = FleetOps.Models.Route;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class RouteConfiguration : IEntityTypeConfiguration<Route>
{
    public void Configure(EntityTypeBuilder<Route> builder)
    {
        builder.ToTable("Route");
        builder.HasKey(x => x.RouteId);
        builder.Property(x => x.StartLocation).IsRequired().HasMaxLength(300);
        builder.Property(x => x.EndLocation).IsRequired().HasMaxLength(300);
        builder.Property(x => x.EstimatedDistance).HasPrecision(10, 2);
        builder.Property(x => x.RouteStatus).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(x => x.Delivery).WithOne(d => d.Route)
            .HasForeignKey<Route>(x => x.DeliveryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.DeliveryId).IsUnique();   // 1 delivery : 0..1 route
    }
}
