namespace BeadyWork.Web.Domain;

public class Photo
{
    public Guid PurchaseId { get; set; }
    public required string ObjectKey { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
