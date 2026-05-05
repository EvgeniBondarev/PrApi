using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrApi.Domain.Entities;

namespace PrApi.Data.Configurations;

public class VendorCategoryConfiguration : IEntityTypeConfiguration<VendorCategory>
{
    public void Configure(EntityTypeBuilder<VendorCategory> builder)
    {
        builder.ToTable("vendor_categories");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
        builder.Property(x => x.VendorCode).HasColumnName("vendor_code").HasMaxLength(255).IsRequired();
        builder.Property(x => x.ParentId).HasColumnName("parent_id");

        builder.HasIndex(x => x.Name).IsUnique().HasDatabaseName("uk_name");
        builder.HasIndex(x => x.ParentId).HasDatabaseName("idx_parent");

        builder.HasOne(x => x.Parent)
            .WithMany(x => x.Children)
            .HasForeignKey(x => x.ParentId)
            .HasConstraintName("fk_vc_parent")
            .OnDelete(DeleteBehavior.SetNull);
    }
}
