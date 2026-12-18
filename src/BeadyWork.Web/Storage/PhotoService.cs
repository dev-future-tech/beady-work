using BeadyWork.Web.Data;
using BeadyWork.Web.Domain;

namespace BeadyWork.Web.Storage;

/// <summary>An uploaded object that no record refers to yet.</summary>
public record StagedPhoto(Photo Photo, PendingObjectDeletion Cleanup);

public class PhotoService(
    AppDbContext db, PhotoProcessor processor, IObjectStore store, ObjectDeletions deletions, TimeProvider clock)
{
    /// <summary>
    /// Processes and uploads a photo. A deletion is queued first and cancelled when the record is saved,
    /// so a failure or crash in between leaves no orphaned object.
    /// </summary>
    public async Task<StagedPhoto> StageAsync(IFormFile file, Guid userId, CancellationToken cancel)
    {
        if (file.Length > PhotoProcessor.MaximumBytes)
        {
            throw new PhotoRejectedException("The photo must be 10 MB or smaller.");
        }

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancel);
        var processed = await processor.ProcessAsync(buffer.ToArray(), cancel);

        var key = $"{userId}/{Guid.NewGuid()}";
        var cleanup = deletions.Queue(key, TimeSpan.FromHours(1));
        await db.SaveChangesAsync(cancel);
        await store.PutAsync(key, processed.Content, processed.ContentType, cancel);

        var photo = new Photo
        {
            ObjectKey = key,
            ContentType = processed.ContentType,
            SizeBytes = processed.Content.Length,
            CreatedAt = clock.GetUtcNow(),
        };
        return new StagedPhoto(photo, cleanup);
    }
}
