using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class RouteStopConfiguration : IEntityTypeConfiguration<RouteStop>
{
    public void Configure(EntityTypeBuilder<RouteStop> builder)
    {
        builder.ToTable("RouteStop");
        builder.HasKey(x => x.RouteStopId);
        builder.Property(x => x.Location).IsRequired().HasMaxLength(300);
        builder.Property(x => x.StopType).HasConversion<string>().HasMaxLength(30).IsRequired();

        builder.HasOne(x => x.Route).WithMany(r => r.Stops)
            .HasForeignKey(x => x.RouteId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.RouteId, x.StopOrder }).IsUnique();
    }
}
