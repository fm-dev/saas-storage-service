using Microsoft.EntityFrameworkCore;
using SaasStorage.Domain.Entitty;
using SaasStorage.Infrastructure.Persistence.Configurations;

namespace SaasStorage.Infrastructure.Persistence.Context;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Document> Documents => Set<Document>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new DocumentConfiguration());
    }
}
