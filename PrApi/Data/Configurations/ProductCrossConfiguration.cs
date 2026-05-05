using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrApi.Domain.Entities;

namespace PrApi.Data.Configurations;

public class ProductCrossConfiguration : IEntityTypeConfiguration<ProductCross>
{
    public void Configure(EntityTypeBuilder<ProductCross> builder)
    {
        builder.ToTable("product_crosses");
        builder.HasKey(x => new { x.ProductId, x.OriginalId });
        builder.Property(x => x.ProductId).HasColumnName("product_id");
        builder.Property(x => x.OriginalId).HasColumnName("original_id");

        builder.HasIndex(x => x.OriginalId).HasDatabaseName("idx_original");

        builder.HasOne(x => x.Product)
            .WithMany(x => x.CrossesAsAnalog)
            .HasForeignKey(x => x.ProductId)
            .HasConstraintName("fk_cross_product")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Original)
            .WithMany(x => x.CrossesAsOriginal)
            .HasForeignKey(x => x.OriginalId)
            .HasConstraintName("fk_cross_original")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
