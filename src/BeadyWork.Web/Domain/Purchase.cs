namespace BeadyWork.Web.Domain;

/// <summary>One product bought.</summary>
public class Purchase
{
    public const int NameMaxLength = 200;

    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    /// <summary>Identifies the form submission, so a resubmit creates nothing new.</summary>
    public Guid SubmissionId { get; set; }
    public required string ProductName { get; set; }
    public required string StoreName { get; set; }
    public decimal Amount { get; set; }
    public required string Currency { get; set; }
    public DateOnly PurchasedDate { get; set; }
    public TimeOnly PurchasedTime { get; set; }
    /// <summary>The zone the date and time were entered in.</summary>
    public required string TimeZone { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    /// <summary>Row version used to detect concurrent edits.</summary>
    public uint Version { get; set; }
    public Photo? Photo { get; set; }
}
