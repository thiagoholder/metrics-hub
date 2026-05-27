using MetricsHub.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace MetricsHub.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<NormalizedEvent> Events => Set<NormalizedEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new NormalizedEventConfiguration());
    }
}
