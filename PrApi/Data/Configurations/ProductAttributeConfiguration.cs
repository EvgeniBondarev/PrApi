using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrApi.Domain.Entities;

namespace PrApi.Data.Configurations;

public class ProductAttributeConfiguration : IEntityTypeConfiguration<ProductAttribute>
{
    public void Configure(EntityTypeBuilder<ProductAttribute> builder)
    {
        builder.ToTable("product_attributes");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.ProductId).HasColumnName("product_id");
        builder.Property(x => x.AttributeId).HasColumnName("attribute_id");
        builder.Property(x => x.Value).HasColumnName("value").HasColumnType("text");

        builder.HasIndex(x => new { x.ProductId, x.AttributeId }).IsUnique().HasDatabaseName("uk_product_attr");
        builder.HasIndex(x => x.AttributeId).HasDatabaseName("idx_attr");

        builder.HasOne(x => x.Product)
            .WithMany(x => x.Attributes)
            .HasForeignKey(x => x.ProductId)
            .HasConstraintName("fk_pa_product")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Attribute)
            .WithMany(x => x.ProductAttributes)
            .HasForeignKey(x => x.AttributeId)
            .HasConstraintName("fk_pa_attr")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
