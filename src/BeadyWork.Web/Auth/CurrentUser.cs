using BeadyWork.Web.Config;
using BeadyWork.Web.Data;
using BeadyWork.Web.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace BeadyWork.Web.Auth;

/// <summary>The signed-in user's record, created on first use.</summary>
public class CurrentUser(
    AppDbContext db, IHttpContextAccessor accessor, IOptions<AppOptions> options, TimeProvider clock)
{
    private User? _user;

    public async Task<User> GetAsync()
    {
        if (_user is not null)
        {
            return _user;
        }

        var context = accessor.HttpContext!;
        var subject = context.User.FindFirst("sub")
            ?? throw new InvalidOperationException("The sign-in has no subject.");
        var issuer = context.User.FindFirst("iss")?.Value ?? subject.Issuer;
        var zone = TimeZones.Find(context.Request.Cookies["tz"])?.Id;

        _user = await FindAsync(issuer, subject.Value) ?? await CreateAsync(issuer, subject.Value, zone ?? "Etc/UTC");
        if (zone is not null && zone != _user.TimeZone)
        {
            _user.TimeZone = zone;
            await db.SaveChangesAsync();
        }

        return _user;
    }

    private Task<User?> FindAsync(string issuer, string subject) =>
        db.Users.SingleOrDefaultAsync(u => u.Issuer == issuer && u.Subject == subject);

    private async Task<User> CreateAsync(string issuer, string subject, string zone)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Issuer = issuer,
            Subject = subject,
            Currency = options.Value.DefaultCurrency,
            TimeZone = zone,
            CreatedAt = clock.GetUtcNow(),
        };
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync();
            return user;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another first request created it.
            db.Entry(user).State = EntityState.Detached;
            return (await FindAsync(issuer, subject))!;
        }
    }
}
