using BeadyWork.Web.Config;
using Microsoft.EntityFrameworkCore;

namespace BeadyWork.Web.Data;

public static class Migrator
{
    /// <summary>The <c>migrate</c> command: a controlled deployment step that needs only the database.</summary>
    public static async Task<int> RunAsync(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        var connection = builder.Configuration.RequireConnectionString();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection).Options);

        // Wait for a database that is still starting.
        for (var attempt = 1; !await db.Database.CanConnectAsync() && attempt < 30; attempt++)
        {
            await Task.Delay(TimeSpan.FromSeconds(2));
        }

        await db.Database.MigrateAsync();
        Console.WriteLine("Database migrated.");
        return 0;
    }
}
