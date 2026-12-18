using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Encodings.Web;
using BeadyWork.Web.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace BeadyWork.IntegrationTests.Infrastructure;

/// <summary>
/// The real application against real PostgreSQL and SeaweedFS. The signed-in user comes from request
/// headers; challenges and refusals still go through the real OpenID Connect and cookie handlers.
/// </summary>
public class AppFactory(Containers containers) : WebApplicationFactory<Program>
{
    public const string SubjectHeader = "X-Test-Sub";
    public const string RolesHeader = "X-Test-Roles";

    private static readonly string Certificate = CreateCertificate();

    public TestTimeProvider Clock { get; } = new();

    /// <summary>Point this elsewhere to simulate a storage outage.</summary>
    public string? StorageUrl { get; init; }

    public static string CreateCertificate()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=beady-test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        return Convert.ToBase64String(certificate.Export(X509ContentType.Pfx, "test"));
    }

    protected virtual Dictionary<string, string?> Settings() => new()
    {
        ["ConnectionStrings:Database"] = containers.Database,
        ["Oidc:Authority"] = "https://idp.test/realms/beady",
        ["Oidc:ClientId"] = "beady-web",
        ["Oidc:ClientSecret"] = "test-only",
        ["ObjectStorage:ServiceUrl"] = StorageUrl ?? containers.StorageUrl,
        ["ObjectStorage:Region"] = "us-east-1",
        ["ObjectStorage:Bucket"] = Containers.Bucket,
        ["ObjectStorage:ForcePathStyle"] = "true",
        ["ObjectStorage:AccessKey"] = Containers.AccessKey,
        ["ObjectStorage:SecretKey"] = Containers.SecretKey,
        ["DataProtection:Certificate"] = Certificate,
        ["DataProtection:CertificatePassword"] = "test",
        ["App:DefaultCurrency"] = "AUD",
        ["App:PublicUrl"] = "http://localhost",
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        foreach (var (key, value) in Settings())
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            UseTestSignIn(services);
        });
    }

    protected virtual void UseTestSignIn(IServiceCollection services)
    {
        services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, HeaderAuthentication>("Test", null);
        services.PostConfigure<AuthenticationOptions>(o => o.DefaultAuthenticateScheme = "Test");
        services.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, o =>
        {
            var configuration = new OpenIdConnectConfiguration
            {
                Issuer = "https://idp.test/realms/beady",
                AuthorizationEndpoint = "https://idp.test/auth",
                TokenEndpoint = "https://idp.test/token",
                EndSessionEndpoint = "https://idp.test/logout",
            };
            o.Configuration = configuration;
            o.ConfigurationManager = new Microsoft.IdentityModel.Protocols.StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
        });
    }

    protected override Microsoft.Extensions.Hosting.IHost CreateHost(Microsoft.Extensions.Hosting.IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
        return host;
    }

    public HttpClient Anonymous() => CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    public HttpClient SignedIn(string? subject = null, string roles = "app-user")
    {
        var client = Anonymous();
        client.DefaultRequestHeaders.Add(SubjectHeader, subject ?? Guid.NewGuid().ToString());
        client.DefaultRequestHeaders.Add(RolesHeader, roles);
        return client;
    }

    private sealed class HeaderAuthentication(
        IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(SubjectHeader, out var subject))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new List<Claim> { new("iss", "https://idp.test/realms/beady"), new("sub", subject.ToString()), new("name", "Test") };
            claims.AddRange(Request.Headers[RolesHeader].ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries).Select(r => new Claim("roles", r)));
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test", "name", "roles"));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
        }
    }
}
