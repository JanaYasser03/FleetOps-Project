using FleetOps.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleetOps.Data.Configurations;

public class VehicleDocumentConfiguration : IEntityTypeConfiguration<VehicleDocument>
{
    public void Configure(EntityTypeBuilder<VehicleDocument> builder)
    {
        builder.ToTable("VehicleDocument", table =>
        {
            table.HasCheckConstraint("CK_VehicleDocument_ExpiryDate", "[ExpiryDate] >= [IssueDate]");
        });

        builder.HasKey(d => d.DocumentId);

        builder.Property(d => d.DocumentType).HasConversion<string>().HasMaxLength(50);
        builder.Property(d => d.DocumentNumber).IsRequired().HasMaxLength(100);
        builder.Property(d => d.IssueDate).HasColumnType("date");
        builder.Property(d => d.ExpiryDate).HasColumnType("date");
        builder.Property(d => d.DocumentReference).HasMaxLength(500);

        // One vehicle has many documents. Deleting a vehicle deletes its documents.
        builder.HasOne(d => d.Vehicle)
               .WithMany(v => v.Documents)
               .HasForeignKey(d => d.VehicleId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
