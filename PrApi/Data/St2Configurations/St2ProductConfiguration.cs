using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrApi.Domain.St2Entities;

namespace PrApi.Data.St2Configurations;

public class St2ProductConfiguration : IEntityTypeConfiguration<St2Product>
{
    public void Configure(EntityTypeBuilder<St2Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("Id");
        builder.Property(x => x.Article).HasColumnName("Article").HasMaxLength(255);
        builder.Property(x => x.OzonProductId).HasColumnName("OzonProductId").HasMaxLength(50);
        builder.Property(x => x.FboOzonSkuId).HasColumnName("FboOzonSkuId").HasMaxLength(50);
        builder.Property(x => x.FbsOzonSkuId).HasColumnName("FbsOzonSkuId").HasMaxLength(50);
        builder.Property(x => x.CommercialCategory).HasColumnName("CommercialCategory").HasMaxLength(255);
        builder.Property(x => x.ImageUrl).HasColumnName("ImageUrl").HasMaxLength(2048);
        builder.Property(x => x.Barcode).HasColumnName("Barcode").HasMaxLength(255);
        builder.Property(x => x.Volume).HasColumnName("Volume");
        builder.Property(x => x.VolumetricWeight).HasColumnName("VolumetricWeight");
        builder.Property(x => x.Weight).HasColumnName("Weight").HasPrecision(65, 30);
        builder.Property(x => x.CurrentPriceWithDiscount).HasColumnName("CurrentPriceWithDiscount").HasPrecision(65, 30);
        builder.Property(x => x.ReplacementProductId).HasColumnName("ReplacementProductId");

        builder.HasOne(x => x.ReplacementProduct)
            .WithMany(x => x.ReplacementForProducts)
            .HasForeignKey(x => x.ReplacementProductId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
