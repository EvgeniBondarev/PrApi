using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrApi.Domain.Entities;

namespace PrApi.Data.Configurations;

public class MnkAttributeConfiguration : IEntityTypeConfiguration<MnkAttribute>
{
    public void Configure(EntityTypeBuilder<MnkAttribute> builder)
    {
        builder.ToTable("attributes");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(512).IsRequired();
        builder.HasIndex(x => x.Name).IsUnique().HasDatabaseName("uk_name");
    }
}
