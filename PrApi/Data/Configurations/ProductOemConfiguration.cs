using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrApi.Domain.Entities;

namespace PrApi.Data.Configurations;

public class ProductOemConfiguration : IEntityTypeConfiguration<ProductOem>
{
    public void Configure(EntityTypeBuilder<ProductOem> builder)
    {
        builder.ToTable("product_oem");
        builder.HasKey(x => new { x.ProductId, x.OemId });
        builder.Property(x => x.ProductId).HasColumnName("product_id");
        builder.Property(x => x.OemId).HasColumnName("oem_id");

        builder.HasIndex(x => x.OemId).HasDatabaseName("idx_oem");

        builder.HasOne(x => x.Product)
            .WithMany(x => x.Oems)
            .HasForeignKey(x => x.ProductId)
            .HasConstraintName("fk_po_product")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.OemCode)
            .WithMany(x => x.ProductOems)
            .HasForeignKey(x => x.OemId)
            .HasConstraintName("fk_po_oem")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
