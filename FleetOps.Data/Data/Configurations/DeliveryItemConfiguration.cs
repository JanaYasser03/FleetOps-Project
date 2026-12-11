using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class DeliveryItemConfiguration : IEntityTypeConfiguration<DeliveryItem>
{
    public void Configure(EntityTypeBuilder<DeliveryItem> builder)
    {
        builder.ToTable("DeliveryItem", table =>
            table.HasCheckConstraint("CK_DeliveryItem_Quantity", "[Quantity] > 0"));

        builder.HasKey(x => x.DeliveryItemId);
        builder.Property(x => x.ItemName).IsRequired().HasMaxLength(150);
        builder.Property(x => x.UnitWeight).HasPrecision(10, 3);
        builder.Property(x => x.Length).HasPrecision(10, 2);
        builder.Property(x => x.Width).HasPrecision(10, 2);
        builder.Property(x => x.Height).HasPrecision(10, 2);

        builder.HasOne(x => x.Delivery).WithMany(d => d.Items)
            .HasForeignKey(x => x.DeliveryId).OnDelete(DeleteBehavior.Cascade);
    }
}
