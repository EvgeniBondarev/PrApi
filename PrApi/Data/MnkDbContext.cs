using Microsoft.EntityFrameworkCore;
using PrApi.Domain.Entities;

namespace PrApi.Data;

public class MnkDbContext(DbContextOptions<MnkDbContext> options) : DbContext(options)
{
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<VendorCategory> VendorCategories => Set<VendorCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();
    public DbSet<ProductCross> ProductCrosses => Set<ProductCross>();
    public DbSet<ProductOem> ProductOems => Set<ProductOem>();
    public DbSet<MnkAttribute> Attributes => Set<MnkAttribute>();
    public DbSet<OemCode> OemCodes => Set<OemCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("MNK");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MnkDbContext).Assembly);
    }
}
