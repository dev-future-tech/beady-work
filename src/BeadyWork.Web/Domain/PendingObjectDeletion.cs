namespace BeadyWork.Web.Domain;

/// <summary>A stored object that must be removed. Written in the same transaction as the change that dropped it.</summary>
public class PendingObjectDeletion
{
    public long Id { get; set; }
    public required string ObjectKey { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
