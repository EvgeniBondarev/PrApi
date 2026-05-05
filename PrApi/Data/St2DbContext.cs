using Microsoft.EntityFrameworkCore;
using PrApi.Domain.St2Entities;

namespace PrApi.Data;

public class St2DbContext(DbContextOptions<St2DbContext> options) : DbContext(options)
{
    public DbSet<St2Product> Products => Set<St2Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(St2DbContext).Assembly);
    }
}
