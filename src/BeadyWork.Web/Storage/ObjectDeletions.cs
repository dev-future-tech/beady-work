using BeadyWork.Web.Data;
using BeadyWork.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeadyWork.Web.Storage;

/// <summary>The queue of stored objects to remove. Safe to process from several replicas.</summary>
public class ObjectDeletions(AppDbContext db, IObjectStore store, TimeProvider clock, ILogger<ObjectDeletions> logger)
{
    /// <summary>Adds to the current unit of work; the caller saves.</summary>
    public PendingObjectDeletion Queue(string objectKey, TimeSpan delay = default)
    {
        var now = clock.GetUtcNow();
        var pending = new PendingObjectDeletion { ObjectKey = objectKey, CreatedAt = now, NextAttemptAt = now + delay };
        db.PendingObjectDeletions.Add(pending);
        return pending;
    }

    public async Task ProcessDueAsync(CancellationToken cancel)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancel);
        var now = clock.GetUtcNow();
        var due = await db.PendingObjectDeletions
            .FromSql($"SELECT * FROM pending_object_deletions WHERE next_attempt_at <= {now} ORDER BY id LIMIT 20 FOR UPDATE SKIP LOCKED")
            .ToListAsync(cancel);

        foreach (var pending in due)
        {
            try
            {
                await store.DeleteAsync(pending.ObjectKey, cancel);
                db.PendingObjectDeletions.Remove(pending);
            }
            catch (ObjectStoreException)
            {
                pending.Attempts++;
                pending.NextAttemptAt = now + TimeSpan.FromSeconds(Math.Min(3600, 30 * Math.Pow(2, Math.Min(pending.Attempts, 10))));
                logger.LogWarning("Could not delete a stored object; attempt {Attempts}", pending.Attempts);
            }
        }

        await db.SaveChangesAsync(cancel);
        await transaction.CommitAsync(cancel);
    }
}
