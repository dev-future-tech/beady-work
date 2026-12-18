using BeadyWork.Web.Auth;
using BeadyWork.Web.Config;
using BeadyWork.Web.Data;
using BeadyWork.Web.Storage;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

if (args is ["migrate", ..])
{
    return await Migrator.RunAsync(args[1..]);
}

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
// Request and SQL logs could carry purchase details.
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.Hosting.Lifetime", LogLevel.Information);

builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseNpgsql(services.GetRequiredService<IConfiguration>().RequireConnectionString()));
_ = builder.Configuration.RequireConnectionString();

builder.AddSharedDataProtection();
var oidc = builder.AddOidcSignIn();
builder.Require<ObjectStorageOptions>(ObjectStorageOptions.Section);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IObjectStore, S3ObjectStore>();
builder.Services.AddSingleton<PhotoProcessor>();
builder.Services.AddScoped<ObjectDeletions>();
builder.Services.AddScoped<PhotoService>();
builder.Services.AddScoped<PurchaseStore>();
builder.Services.AddScoped<DailyReportQuery>();
builder.Services.AddScoped<CurrentUser>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHostedService<ObjectDeletionWorker>();

builder.Services.AddRazorPages();
builder.Services.AddAntiforgery(o =>
{
    o.Cookie.Name = "beady.antiforgery";
    // Secure whenever the request is HTTPS; requiring it would break plain-HTTP localhost.
    o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddHealthChecks().AddCheck<SchemaHealthCheck>("database", tags: ["ready"]);

var app = builder.Build();

// A load balancer terminates TLS in front of the application.
var forwarded = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedProto };
forwarded.KnownIPNetworks.Clear();
forwarded.KnownProxies.Clear();
app.UseForwardedHeaders(forwarded);

// Sign-in and sign-out forms redirect to the identity provider, which form-action must allow.
var identityOrigin = new Uri(oidc.Authority).GetLeftPart(UriPartial.Authority);
var contentSecurityPolicy =
    $"default-src 'self'; object-src 'none'; base-uri 'self'; frame-ancestors 'none'; form-action 'self' {identityOrigin}";

app.Use((context, next) =>
{
    var headers = context.Response.Headers;
    headers.ContentSecurityPolicy = contentSecurityPolicy;
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "same-origin";
    return next(context);
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseExceptionHandler("/error");
app.UseStatusCodePages("text/plain", "Request failed with status {0}.");
app.UseStaticFiles();

// Nothing personal may be cached, so it cannot be read back after sign-out.
// Set as the response starts, so it does not collide with the header the anti-forgery system writes.
app.Use((context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        if (!headers.CacheControl.ToString().Contains("no-store", StringComparison.Ordinal)
            || !headers.CacheControl.ToString().Contains("private", StringComparison.Ordinal))
        {
            headers.CacheControl = "no-store";
        }

        return Task.CompletedTask;
    });
    return next(context);
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();
app.MapRazorPages();

await app.RunAsync();
return 0;
