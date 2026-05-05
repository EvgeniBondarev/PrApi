using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrApi.Domain.Entities;

namespace PrApi.Data.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Article).HasColumnName("article").HasMaxLength(255).IsRequired();
        builder.Property(x => x.BrandId).HasColumnName("brand_id");
        builder.Property(x => x.VendorCode).HasColumnName("vendor_code").HasMaxLength(255).IsRequired();
        builder.Property(x => x.VendorCategoryId).HasColumnName("vendor_category_id");
        builder.Property(x => x.Barcode).HasColumnName("barcode").HasMaxLength(255);
        builder.Property(x => x.IsOriginal).HasColumnName("is_original").IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime");

        builder.HasIndex(x => new { x.Article, x.BrandId }).IsUnique().HasDatabaseName("uk_article_brand");
        builder.HasIndex(x => x.Barcode).IsUnique().HasDatabaseName("uk_barcode");
        builder.HasIndex(x => x.BrandId).HasDatabaseName("idx_brand");
        builder.HasIndex(x => x.VendorCategoryId).HasDatabaseName("idx_category");
        builder.HasIndex(x => x.IsOriginal).HasDatabaseName("idx_is_original");

        builder.HasOne(x => x.Brand)
            .WithMany(x => x.Products)
            .HasForeignKey(x => x.BrandId)
            .HasConstraintName("fk_p_brand")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.VendorCategory)
            .WithMany(x => x.Products)
            .HasForeignKey(x => x.VendorCategoryId)
            .HasConstraintName("fk_p_category")
            .OnDelete(DeleteBehavior.SetNull);
    }
}
