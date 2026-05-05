using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrApi.Domain.Entities;

namespace PrApi.Data.Configurations;

public class OemCodeConfiguration : IEntityTypeConfiguration<OemCode>
{
    public void Configure(EntityTypeBuilder<OemCode> builder)
    {
        builder.ToTable("oem_codes");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(255).IsRequired();
        builder.Property(x => x.Mark).HasColumnName("mark").HasMaxLength(255);

        builder.HasIndex(x => new { x.Code, x.Mark }).IsUnique().HasDatabaseName("uk_code_mark");
    }
}
