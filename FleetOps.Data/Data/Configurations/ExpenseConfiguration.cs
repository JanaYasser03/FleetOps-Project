using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.HasKey(e => e.ExpenseID);

        builder.Property(e => e.ExpenseType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(e => e.Amount)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(e => e.ExpenseDate)
            .IsRequired();

        builder.Property(e => e.Description)
            .IsRequired(false);

        builder.HasOne(e => e.Vehicle)
            .WithMany()
            .HasForeignKey(e => e.VehicleID)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Driver)
            .WithMany()
            .HasForeignKey(e => e.DriverID)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Delivery)
            .WithMany()
            .HasForeignKey(e => e.DeliveryID)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.ApplicationUser)
            .WithMany()
            .HasForeignKey(e => e.ApplicationUserID)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

