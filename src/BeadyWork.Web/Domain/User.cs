namespace BeadyWork.Web.Domain;

public class User
{
    public Guid Id { get; set; }
    public required string Issuer { get; set; }
    public required string Subject { get; set; }
    /// <summary>ISO 4217 code.</summary>
    public required string Currency { get; set; }
    /// <summary>IANA time zone ID, last seen from the browser.</summary>
    public required string TimeZone { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
