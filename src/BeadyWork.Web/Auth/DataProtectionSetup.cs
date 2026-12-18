using System.Security.Cryptography.X509Certificates;
using BeadyWork.Web.Config;
using BeadyWork.Web.Data;
using Microsoft.AspNetCore.DataProtection;

namespace BeadyWork.Web.Auth;

public static class DataProtectionSetup
{
    /// <summary>Keys live in PostgreSQL, encrypted, so the container keeps no state.</summary>
    public static void AddSharedDataProtection(this WebApplicationBuilder builder)
    {
        var settings = builder.Require<DataProtectionSettings>(DataProtectionSettings.Section);
        var certificate = X509CertificateLoader.LoadPkcs12(
            Convert.FromBase64String(settings.Certificate), settings.CertificatePassword);

        builder.Services.AddDataProtection()
            .SetApplicationName("BeadyWork")
            .PersistKeysToDbContext<AppDbContext>()
            .ProtectKeysWithCertificate(certificate)
            .UnprotectKeysWithAnyCertificate(certificate);
    }
}
