using BeadyWork.Web.Domain;
using BeadyWork.Web.Storage;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BeadyWork.Web.Data;

/// <summary>Every method takes the owner's ID, so one user can never reach another's purchases.</summary>
public class PurchaseStore(AppDbContext db, ObjectDeletions deletions)
{
    public Task<Purchase?> GetAsync(Guid userId, Guid id) =>
        db.Purchases.Include(p => p.Photo).SingleOrDefaultAsync(p => p.UserId == userId && p.Id == id);

    public Task<List<Purchase>> ListAsync(Guid userId, DateOnly date) =>
        db.Purchases.AsNoTracking().Include(p => p.Photo)
            .Where(p => p.UserId == userId && p.PurchasedDate == date)
            .OrderBy(p => p.PurchasedTime).ThenBy(p => p.CreatedAt)
            .ToListAsync();

    /// <summary>
    /// Saves a purchase and returns its ID. An exact repeat of a submission changes nothing; a form that was
    /// changed and sent again, after going back in the browser, is a new purchase.
    /// </summary>
    public async Task<Guid> CreateAsync(Purchase purchase, StagedPhoto? photo)
    {
        var existing = await FindSubmissionAsync(purchase);
        if (existing is not null)
        {
            if (SameEntry(existing, purchase))
            {
                return existing.Id;
            }

            purchase.SubmissionId = Guid.NewGuid();
        }

        db.Purchases.Add(purchase);
        if (photo is not null)
        {
            purchase.Photo = photo.Photo;
            db.PendingObjectDeletions.Remove(photo.Cleanup);
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // The same submission arrived twice at once; the queued cleanup removes the spare photo.
            db.ChangeTracker.Clear();
            return (await FindSubmissionAsync(purchase))!.Id;
        }

        return purchase.Id;
    }

    private Task<Purchase?> FindSubmissionAsync(Purchase purchase) =>
        db.Purchases.AsNoTracking()
            .SingleOrDefaultAsync(p => p.UserId == purchase.UserId && p.SubmissionId == purchase.SubmissionId);

    private static bool SameEntry(Purchase a, Purchase b) =>
        a.ProductName == b.ProductName && a.StoreName == b.StoreName && a.Amount == b.Amount
        && a.PurchasedDate == b.PurchasedDate && a.PurchasedTime == b.PurchasedTime;

    /// <summary>
    /// Saves changes made to a purchase from <see cref="GetAsync"/>. Returns false if someone else changed
    /// it after <paramref name="version"/> was read.
    /// </summary>
    public async Task<bool> UpdateAsync(Purchase purchase, uint version, StagedPhoto? photo, bool removePhoto)
    {
        db.Entry(purchase).Property(p => p.Version).OriginalValue = version;
        // Always write the row, so the version is checked even when only the photo changed.
        db.Entry(purchase).Property(p => p.UpdatedAt).IsModified = true;

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            if (purchase.Photo is not null && (photo is not null || removePhoto))
            {
                deletions.Queue(purchase.Photo.ObjectKey);
                db.Photos.Remove(purchase.Photo);
                await db.SaveChangesAsync();
            }

            if (photo is not null)
            {
                photo.Photo.PurchaseId = purchase.Id;
                db.Photos.Add(photo.Photo);
                db.PendingObjectDeletions.Remove(photo.Cleanup);
            }

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task DeleteAsync(Purchase purchase)
    {
        if (purchase.Photo is not null)
        {
            deletions.Queue(purchase.Photo.ObjectKey);
        }

        db.Purchases.Remove(purchase);
        await db.SaveChangesAsync();
    }
}
