using System.ComponentModel.DataAnnotations;

namespace BeadyWork.Web.Config;

public class OidcOptions
{
    public const string Section = "Oidc";

    [Required] public string Authority { get; set; } = "";
    public string? MetadataAddress { get; set; }
    [Required] public string ClientId { get; set; } = "";
    [Required] public string ClientSecret { get; set; } = "";
    public bool RequireHttpsMetadata { get; set; } = true;
}

public class ObjectStorageOptions
{
    public const string Section = "ObjectStorage";

    /// <summary>Empty for Amazon S3.</summary>
    public string? ServiceUrl { get; set; }
    [Required] public string Region { get; set; } = "";
    [Required] public string Bucket { get; set; } = "";
    public bool ForcePathStyle { get; set; }
    public string? AccessKey { get; set; }
    public string? SecretKey { get; set; }
}

public class DataProtectionSettings
{
    public const string Section = "DataProtection";

    [Required] public string Certificate { get; set; } = "";
    [Required] public string CertificatePassword { get; set; } = "";
}

public class AppOptions
{
    public const string Section = "App";

    [Required, RegularExpression("^[A-Z]{3}$")] public string DefaultCurrency { get; set; } = "";
    [Required, Url] public string PublicUrl { get; set; } = "";
}
