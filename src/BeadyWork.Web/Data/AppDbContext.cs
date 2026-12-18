using System.Text.RegularExpressions;
using BeadyWork.Web.Domain;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BeadyWork.Web.Data;

public partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<Photo> Photos => Set<Photo>();
    public DbSet<PendingObjectDeletion> PendingObjectDeletions => Set<PendingObjectDeletion>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.Entity<DataProtectionKey>().ToTable("data_protection_keys");

        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetProperties()))
        {
            // xmin is a PostgreSQL system column and keeps its name.
            if (property.Name != nameof(Purchase.Version))
            {
                property.SetColumnName(SnakeCase().Replace(property.Name, "_").ToLowerInvariant());
            }
        }
    }

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex SnakeCase();
}
