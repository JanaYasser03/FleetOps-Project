using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customer");
        builder.HasKey(x => x.CustomerId);
        builder.Property(x => x.FullName).IsRequired().HasMaxLength(150);
        builder.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.Address).IsRequired().HasMaxLength(300);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");

        // Optional login for the customer (same idea as Driver.UserId).
        builder.Property(x => x.UserId).HasMaxLength(450);

        // One customer <-> one account. The filter is needed because most customers
        // have no account at all, and SQL Server allows only one NULL in a plain unique index.
        builder.HasIndex(x => x.UserId)
               .IsUnique()
               .HasFilter("[UserId] IS NOT NULL");

        builder.HasOne(x => x.User)
               .WithOne()
               .HasForeignKey<Customer>(x => x.UserId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
