using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.ToTable("Expense", table =>
        {
            table.HasCheckConstraint("CK_Expense_Amount", "[Amount] > 0");
        });

        builder.HasKey(e => e.ExpenseId);

        builder.Property(e => e.ExpenseType).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Amount).HasPrecision(10, 2);
        builder.Property(e => e.ExpenseDate).HasColumnType("date");
        builder.Property(e => e.Description).HasMaxLength(500);

        builder.HasOne(e => e.Vehicle)
               .WithMany()
               .HasForeignKey(e => e.VehicleId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Driver)
               .WithMany()
               .HasForeignKey(e => e.DriverId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.RecordedByUser)
               .WithMany()
               .HasForeignKey(e => e.RecordedByUserId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}