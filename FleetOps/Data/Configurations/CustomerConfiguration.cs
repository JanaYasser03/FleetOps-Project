using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customer");
        builder.HasOne(x => x.ApplicationUser)
            .WithOne()
            .HasForeignKey<Customer>(x => x.ApplicationUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasKey(x => x.CustomerId);
        builder.Property(x => x.FullName).IsRequired().HasMaxLength(150);
        builder.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.Address).IsRequired().HasMaxLength(300);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(x => x.UserId).HasMaxLength(450);
        builder.HasIndex(x => x.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");

        builder.Property(x => x.UserId).HasMaxLength(450);

        builder.HasIndex(x => x.UserId)
               .IsUnique()
               .HasFilter("[UserId] IS NOT NULL");

        builder.HasOne(x => x.User)
               .WithOne()
               .HasForeignKey<Customer>(x => x.UserId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
