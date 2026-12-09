using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        // Stored as text ("Staff", "Driver", "Customer"), like the other enums in the project.
        // HasDefaultValue fills the column for accounts that existed before it was added.
        builder.Property(u => u.AccountType)
               .HasConversion<string>()
               .HasMaxLength(30)
               .IsRequired()
               .HasDefaultValue(AccountType.Staff);
    }
}
